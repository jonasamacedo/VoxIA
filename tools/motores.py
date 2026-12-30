"""Instalação portátil para desenvolvimento. Não altera serviços ou o PATH."""
import hashlib
import json
import os
import platform
import re
import shutil
import socket
import struct
import subprocess as sp
import sys
import time
import urllib.request as web
import zipfile
from pathlib import Path

OUT = Path(__file__).resolve().parents[1] / "out"
ROOT = OUT / "motores"
MODELS = ROOT / "modelos"
LOCAL = web.build_opener(web.ProxyHandler({}))
PACKAGES = [
    ("ollama/ollama", "ollama-windows-amd64.zip", "ollama.exe"),
    ("ggml-org/llama.cpp", "llama-{tag}-bin-win-cpu-x64.zip", "llama-server.exe"),
]
TAGS = ("0.6b", "1.7b")


def require(ok, message):
    if not ok:
        raise RuntimeError(message)


def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def verify_pe(exe):
    with exe.open("rb") as f:
        require(f.read(2) == b"MZ", "Executável inválido")
        f.seek(60)
        f.seek(struct.unpack("<I", f.read(4))[0])
        require(f.read(6) == b"PE\0\0\x64\x86", "Arquitetura diferente de x64")


def package(repo, pattern, binary):
    print("Consultando versão oficial de", repo, flush=True)
    with web.urlopen("https://api.github.com/repos/"+repo+"/releases/latest", timeout=30) as resp:
        info = json.load(resp)
    tag = info["tag_name"]
    require(re.fullmatch(r"[a-zA-Z0-9._-]+", tag) and tag not in (".", ".."), "Tag inválida")
    name = pattern.format(tag=tag)
    asset = next((a for a in info["assets"] if a["name"] == name), None)
    require(asset and re.fullmatch("sha256:[0-9a-f]{64}", asset.get("digest") or ""), "Pacote ou SHA-256 oficial ausente")
    expected = asset["digest"][7:]
    archive = ROOT / (expected+".zip")
    print(name, tag, round(asset["size"]/1e6), "MB", flush=True)
    if not archive.exists() or digest(archive) != expected:
        url = "https://github.com/"+repo+"/releases/download/"+tag+"/"+name
        tmp = archive.with_suffix(".part")
        with web.urlopen(url, timeout=120) as resp, tmp.open("wb") as target:
            require(resp.url.startswith("https://"), "Redirecionamento inseguro")
            shutil.copyfileobj(resp, target, 1024*1024)
        require(digest(tmp) == expected, "Falha na integridade do ZIP")
        tmp.replace(archive)
    directory = ROOT / expected
    with zipfile.ZipFile(archive) as z:
        require(sum(i.file_size for i in z.infolist()) < shutil.disk_usage(ROOT).free - 3*2**30, "Disco insuficiente para extração")
        for entry in z.namelist():
            require((directory/entry).resolve().is_relative_to(directory.resolve()) and ":" not in entry, "Caminho inválido")
        z.extractall(directory)
    found = list(directory.rglob(binary))
    require(len(found) == 1, "Executável não localizado no pacote")
    exe = found[0]
    verify_pe(exe)
    print("Verificado", repo, tag, expected)
    return exe


def api(port, route, payload=None, timeout=10):
    data = None if payload is None else json.dumps(payload).encode()
    req = web.Request("http://127.0.0.1:"+str(port)+route, data, {"Content-Type":"application/json"})
    with LOCAL.open(req, timeout=timeout) as response:
        return json.load(response)


def free_port(requested=0):
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", requested))
        return sock.getsockname()[1]


def start(args, port, health, env):
    proc = sp.Popen(args, cwd=Path(args[0]).parent, env=env, creationflags=sp.CREATE_NO_WINDOW,
                    stdin=sp.DEVNULL, stdout=sp.DEVNULL, stderr=sp.DEVNULL)
    try:
        for _ in range(240):
            require(proc.poll() is None, "O servidor encerrou durante a inicialização")
            try:
                api(port, health, timeout=1)
                require(proc.poll() is None, "O servidor encerrou")
                return proc
            except OSError:
                time.sleep(.5)
        raise RuntimeError("Servidor indisponível")
    except BaseException:
        stop(proc)
        raise


def stop(proc):
    if proc.poll() is None:
        proc.terminate()
        proc.wait(timeout=10)


def link_model(tag):
    base = ROOT/"ollama-models"
    manifest = json.loads((base/"manifests"/"registry.ollama.ai"/"library"/"qwen3"/tag).read_bytes())
    layer = next(x for x in manifest["layers"] if x["mediaType"] == "application/vnd.ollama.image.model")
    expected = layer["digest"]
    require(re.fullmatch("sha256:[0-9a-f]{64}", expected), "Digest de modelo inválido")
    blob = base/"blobs"/expected.replace(":", "-")
    with blob.open("rb") as f:
        require(f.read(4) == b"GGUF", "Modelo não é GGUF")
    require(digest(blob) == expected[7:], "Hash do modelo diverge do manifesto")
    dest = MODELS/("qwen3-"+tag+"-Q4_K_M.gguf")
    if not dest.exists() or not dest.samefile(blob):
        tmp = dest.with_suffix(".tmp")
        if tmp.exists():
            tmp.unlink()
        tmp.hardlink_to(blob)
        tmp.replace(dest)
    Path(str(dest)+".sha256").write_text(expected[7:], encoding="ascii")
    return dest


def main():
    require(platform.machine().lower() in ("amd64","x86_64"), "Requer Windows x64")
    require((OUT/"VoxIA.exe").exists(), "Compile o VoxIA antes de continuar")
    install = "--instalar" in sys.argv
    config = ROOT/"instalacao.json"
    if install:
        require((OUT/"Benchmark.exe").exists(), "Compile a ferramenta de benchmark antes de instalar")
        require(shutil.disk_usage(OUT).free > 10*2**30, "Reserve 10 GiB para instalar")
        MODELS.mkdir(parents=True, exist_ok=True)
        ollama, llama = [package(*item) for item in PACKAGES]
        settings = {str(x.relative_to(ROOT)):digest(x) for x in (ollama,llama)}
    else:
        require(config.is_file(), "Execute Instalar-IA.cmd primeiro")
        settings = json.loads(config.read_bytes())
        ollama, llama = [ROOT/x for x in settings]
        for x in (ollama,llama):
            require(x.resolve().is_relative_to(ROOT.resolve()) and digest(x)==settings[str(x.relative_to(ROOT))], "Executável modificado")
    env = {k:v for k,v in os.environ.items() if not k.startswith(("LLAMA_ARG_","VOXIA_GGUF","VOXIA_LLAMA_"))}
    env.update(OLLAMA_HOST="127.0.0.1:11434", OLLAMA_NO_CLOUD="1",
               OLLAMA_MODELS=str(ROOT/"ollama-models"), VOXIA_MODELS=str(MODELS),
               VOXIA_OLLAMA_EXE=str(ollama), VOXIA_LLAMA_SERVER=str(llama),
               VOXIA_LLAMA_SHA256=digest(llama), VOXIA_OLLAMA="qwen3:0.6b")
    try:
        free_port(11434)
    except OSError:
        raise RuntimeError("Porta 11434 ocupada. Feche o Ollama pelo próprio menu e tente de novo.")
    if install:
        sp.run([llama,"--version"],env=env,check=True,timeout=30)
    proc = start([ollama,"serve"],11434,"/api/version",env)
    try:
        if install:
            print("Ollama",api(11434,"/api/version")["version"],flush=True)
            for tag in TAGS:
                model = "qwen3:"+tag
                sp.run([ollama,"pull",model],env=env,check=True)
                meta = api(11434,"/api/show",{"model":model})
                require(meta["details"]["quantization_level"].upper()=="Q4_K_M", "Quantização inesperada")
                link_model(tag)
            config.write_text(json.dumps(settings),encoding="utf-8")
            print("Instalação local concluída. Testando os dois motores.",flush=True)
            failures = []
            for tag in TAGS:
                port = free_port()
                child = start([llama,"--model",link_model(tag),"--alias","voxia","--host","127.0.0.1",
                               "--port",str(port),"--ctx-size","4096","--no-webui"],port,"/health",env)
                try:
                    result = api(port,"/v1/chat/completions",{"model":"voxia","messages":[{"role":"user","content":"Responda só com a palavra café. /no_think"}],"max_tokens":128},120)
                    visible = re.sub(r"<think>.*?(?:</think>|$)","",result["choices"][0]["message"]["content"],flags=re.S).strip()
                    ok = "café" in visible.lower()
                    print("llama.cpp",tag,"OK" if ok else "resposta divergente")
                    if not ok:
                        failures.append(tag)
                finally:
                    stop(child)
            with (OUT/"benchmark-local.txt").open("wb") as log:
                run = sp.run([OUT/"Benchmark.exe"], env=env,stdout=log,timeout=420)
            print((OUT/"benchmark-local.txt").read_text(errors="replace"))
            require(not failures and not run.returncode,"Instalado, mas há testes pendentes. Confira os resultados.")
        else:
            sp.run([OUT/"VoxIA.exe"],cwd=OUT,env=env,check=True)
    finally:
        stop(proc)


if __name__=="__main__":
    try:
        main()
    except Exception as error:
        print("Falha:",error)
        sys.exit(1)

