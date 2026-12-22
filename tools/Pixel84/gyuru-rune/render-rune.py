"""규루 3차 도트 시안 (Python 3.11 이상).

--verify 는 표준 라이브러리로 인계 자료만 읽는다.
--render [--only G01 G02] 는 룬 전용 RuneStudio의 Python과 모델, 비어 있는
로컬 8188 포트가 필요하다. 새 파일은 RR/artifacts/gyuru-rune/render에 쓴다.
"""
from pathlib import Path
import argparse
import hashlib
import http.client
import json
import shutil
import sys
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
STUDIO = ROOT.parent / "RuneStudio"
ARCHIVE = ROOT / "docs/pixel84/gyuru-rune"
INPUT = HERE / "Input"
TARGET = ROOT / "artifacts/gyuru-rune/render"
PASSES = TARGET / "Passes"
API = TARGET / "Comfy"
CHECKPOINT = "WAI_Illustrious_SDXL.safetensors"
PREFIX = "RR_Gyuru_Dot1222_V3"

def get_json(f):
    return json.loads(f.read_text(encoding="utf-8-sig"))

def digest(f):
    with f.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()

def save(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

def copy(source, dest):
    if dest.exists():
        if digest(dest) != digest(source):
            raise ValueError("같은 이름의 다른 입력 " + str(dest))
    else:
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, dest)

def setup(reference):
    checks = [(STUDIO/"models/checkpoints"/CHECKPOINT, reference["base_sha256"])]
    patches = reference["patches"]
    if [p["file"] for p in patches] != [s[0] for s in reference["recipe"]["stack"]]:
        raise ValueError("LoRA 목록 불일치")
    for patch in patches:
        checks.append((STUDIO/"models/loras"/patch["file"], patch["sha256"]))
    for f, h in checks:
        if digest(f) != h:
            raise ValueError("모델 해시 불일치 " + f.name)
        print("Verified", f.name, h, flush=True)
    for folder in [PASSES, API, TARGET/"output", TARGET/"logs"]:
        folder.mkdir(exist_ok=True, parents=True)
    for name in ("G.png", "M.png", "SD.png", "Turn.png"):
        copy(INPUT/name, TARGET/"input"/PREFIX/name)

def settings(key, run):
    if key == "Control":
        return "SD", [0,0,832], run["positive"], run["negative"]
    if key in ("Front","Left","Right"):
        n = {"Front":0,"Left":3,"Right":2}[key]
        file = "Turn"
        rect = [n%2*627,n//2*627,627]
        mood = "standing upright, calm confident smile, " + ("front view, looking forward" if n==0 else "side profile, looking right")
    else:
        file = key[0]
        n = int(key[1:])-1
        rect = [n%4*362,n//4*362,362]
        state = "serious, determined, slight frown, closed mouth, amber eyes"
        if key in ("G02","G07","G12","M05","M07","M12"):
            state = "open mouth, battle cry, amber eyes"
        if key in ("G10","M10"):
            state = "eyes squeezed shut, teeth clenched, recoil"
        if key in ("G04","G08","G11","M04","M11"):
            state += ", chin lowered, focused"
        mood = "dynamic battle pose, three quarter view, facing right, empty hands, black turtleneck, " + state
    pos = run["positive"].replace("standing with feet apart, relaxed pose, three-quarter view, facing right",mood)
    neg = run["negative"]
    if file in ("G","M"):
        neg = neg.replace("open mouth, ", "").replace("closed fists, ", "").replace("fist, ", "")
    return file, rect, pos, neg

def graph(key, run):
    file, (x,y,w), pos, neg = settings(key,run)
    items = {}
    def node(idx, name, **kw):
        items[str(idx)] = {"class_type":name, "inputs":kw}
        return [str(idx),0]
    model=node(1,"CheckpointLoaderSimple",ckpt_name=CHECKPOINT)
    for idx, (name,strength,clip) in enumerate(run["stack"],2):
        if clip != 0:
            raise ValueError('LoRA CLIP 강도 불일치')
        model=node(idx,"LoraLoaderModelOnly",model=model,lora_name=name,strength_model=strength)
    image=node(4,"LoadImage",image=PREFIX+"/"+file+".png")
    if file == "Turn":
        white=node(14,"EmptyImage",width=1254,height=1254,batch_size=1,color=16777215)
        image=node(15,"ImageCompositeMasked",destination=image,source=white,x=0,y=0,resize_source=False,mask=["4",1])
    image=node(5,"ImageCrop",image=image,width=w,height=w,x=x,y=y)
    image=node(6,"ImageScale",image=image,width=run["width"],height=run["height"],upscale_method="lanczos",crop="disabled")
    encoded=node(7,"VAEEncode",pixels=image,vae=["1",2])
    positive=node(8,"CLIPTextEncode",text=pos,clip=["1",1])
    negative=node(9,"CLIPTextEncode",text=neg,clip=["1",1])
    sample=node(10,"KSampler",model=model,positive=positive,negative=negative,latent_image=encoded,seed=run["seed"],
        steps=run["steps"],cfg=run["cfg"],sampler_name=run["sampler"],scheduler=run["scheduler"],denoise=run["denoise"])
    result=node(11,"VAEDecode",samples=sample,vae=["1",2])
    node(12,"SaveImage",images=result,filename_prefix=PREFIX+"/"+key)
    return items

def request(route, data=None):
    connection = http.client.HTTPConnection("127.0.0.1",8188,timeout=45)
    try:
        payload = json.dumps(data).encode() if data else None
        connection.request("POST" if data else "GET", route, body=payload, headers={"Content-Type":"application/json"})
        response=connection.getresponse()
        raw=response.read()
        if response.status != 200:
            raise RuntimeError(raw[:1500])
        return json.loads(raw)
    finally:
        connection.close()

def render(key, run):
    network=graph(key,run)
    output=PASSES/(key+".png")
    api=API/(key+".json")
    record=API/(key+".result.json")
    if output.is_file() and record.is_file() and api.is_file():
        if get_json(api) == network and digest(output) == get_json(record)["sha256"]:
            print("cached", key,flush=True)
            return
        raise RuntimeError(key+" 결과가 이미 있습니다. 다른 출력 폴더를 지정하세요.")
    save(api,network)
    start=time.monotonic()
    prompt_id=request("/prompt",{"prompt":network,"client_id":"rr-gyuru-dot1222-v3"})["prompt_id"]
    print("Rendering",key,prompt_id,flush=True)
    while time.monotonic()-start < 480:
        hist=request("/history/"+prompt_id).get(prompt_id)
        if not hist:
            time.sleep(.5)
            continue
        if hist["status"]["status_str"] != "success":
            raise RuntimeError(str(hist["status"])[:1400])
        image=hist["outputs"]["12"]["images"][0]
        if image['subfolder'] != PREFIX or image['type'] != 'output' or Path(image['filename']).name != image['filename']:
            raise ValueError('ComfyUI 출력 경로 불일치')
        f=TARGET/"output"/PREFIX/image["filename"]
        copy(f,output)
        entry={"id":key,"prompt_id":prompt_id,"sha256":digest(output),"seconds":round(time.monotonic()-start,2)}
        save(record,entry)
        print("Rendered",entry,flush=True)
        return
    raise TimeoutError(key)

def verify_cached(jobs):
    """생성 서버나 가중치 없이 묶음의 원본·실행 그래프·생성 결과를 확인한다."""
    evidence = get_json(ARCHIVE/"recipe.json")
    run = evidence["reference"]["recipe"]
    files = evidence["files"]
    if set(files) != {"G.png", "M.png", "SD.png", "Turn.png"}:
        raise ValueError("규루 입력 목록 불일치")
    if files["SD.png"] != run["source"]["sha256"]:
        raise ValueError("SD 원화 기록 불일치")
    for name, value in files.items():
        if digest(INPUT/name) != value:
            raise ValueError("입력 해시 불일치 " + name)
    for key in jobs:
        if graph(key, run) != get_json(HERE/"Comfy"/(key+".json")):
            raise ValueError("렌더 그래프 불일치 " + key)
        result = get_json(HERE/"Comfy"/(key+".result.json"))
        if result["id"] != key or result["sha256"] != digest(ARCHIVE/"Passes"/(key+".png")):
            raise ValueError("렌더 결과 불일치 " + key)
    print("RENDER_OK", len(jobs), "inputs", len(files))
    return evidence["reference"]


def main():
    jobs=["Control","G04","G05","G01","G11","Front","Right","Left"]
    jobs += [c+f"{i:02d}" for c in "GM" for i in range(1,13) if c+f"{i:02d}" not in jobs]
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--verify", action="store_true", help="저장한 생성 기록만 대조")
    mode.add_argument("--render", action="store_true", help="룬 전용 로컬 ComfyUI에서 재생성")
    parser.add_argument("--only", nargs="+", choices=jobs)
    args = parser.parse_args()
    selected = args.only or jobs
    reference = verify_cached(selected)
    if not args.render:
        return

    setup(reference)
    if not (STUDIO/"tools/studio.py").is_file():
        raise FileNotFoundError(STUDIO/"tools/studio.py")
    sys.dont_write_bytecode = True
    sys.path.insert(0, str(STUDIO/"tools"))
    import studio

    # 이 프로세스에서만 입출력 폴더를 바꾼다. 다른 작업에서 시작한 서버는 사용하지 않는다.
    if studio.ready("ComfyUI"):
        raise RuntimeError("로컬 8188 포트의 기존 작업이 끝난 후 다시 실행하세요.")
    studio.LOG = TARGET/"logs"
    port, command = studio.SERVERS["ComfyUI"]
    studio.SERVERS["ComfyUI"] = (port, command + [
        "--input-directory", str(TARGET/"input"), "--output-directory", str(TARGET/"output")
    ])
    studio.launch("ComfyUI")
    if studio.owned("ComfyUI") is None:
        raise RuntimeError("룬 전용 ComfyUI 프로세스를 확인할 수 없습니다.")
    try:
        for key in selected:
            render(key, reference["recipe"])
    finally:
        studio.stop("ComfyUI")


if __name__ == "__main__":
    main()
