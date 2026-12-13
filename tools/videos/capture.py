"""Capture Oggio HTML only, on a loopback origin for WebGPU."""

import base64
import contextlib
import hashlib
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler
from threading import Thread
from shutil import copyfile
from playwright.sync_api import sync_playwright
from series import DOCS, ROOT, ASSETS, CACHE

FONTS = """
@font-face{font-family:Fredoka;font-weight:300 700;src:url('/docs/videos/assets/fredoka.woff2')}
@font-face{font-family:'DM Sans';font-weight:100 1000;src:url('/docs/videos/assets/dm-sans.woff2')}
"""


class Documents(SimpleHTTPRequestHandler):
    def translate_path(self, path):
        requested = (ROOT / self.path.split("?")[0].lstrip("/")).resolve()
        if not requested.is_relative_to(DOCS) or not requested.is_file():
            return str(DOCS / "404")
        return str(requested)

    def log_message(self, *args):
        pass


def save(data, path):
    path.write_bytes(base64.b64decode(data.split(",")[1]))


@contextlib.contextmanager
def browser():
    with ThreadingHTTPServer(("127.0.0.1", 0), Documents) as web, sync_playwright() as pw:
        Thread(target=web.serve_forever, daemon=True).start()
        origin = f"http://127.0.0.1:{web.server_port}"
        browser = pw.chromium.launch(channel="chrome")
        try:
            yield Studio(browser, origin)
        finally:
            browser.close()
            web.shutdown()


class Studio:
    def __init__(self, browser, origin):
        self.origin = origin
        self.browser = browser
        self.source = browser.new_page(device_scale_factor=1.5, color_scheme="light", reduced_motion="reduce")
        self.deck = browser.new_page(
            viewport={"width": 1920, "height": 1080}, color_scheme="light", reduced_motion="reduce"
        )
        self.gpu = browser.new_page()
        self.gpu.goto(origin + "/docs/design-system/foundations/motion.html")
        self.gpu.add_script_tag(url=origin + "/docs/videos/.cache/stage.js")
        self.gpu.evaluate("startStage()")
        for font in ["fredoka", "dm-sans"]:
            package = ROOT / "tools/videos/node_modules/@fontsource-variable" / font
            copyfile(package / f"files/{font}-latin-wght-normal.woff2", ASSETS / (font + ".woff2"))
            copyfile(package / "LICENSE", ASSETS / (font + "-LICENSE.txt"))

    def url(self, path):
        return self.origin + "/" + path.relative_to(ROOT).as_posix()

    def props(self, refresh=False):
        for name in ["calendar", "mark"]:
            target = ASSETS / (name + ".png")
            if refresh or not target.exists():
                save(self.gpu.evaluate("name=>stage.model(name,null,-.4)", name), target)

    def capture(self, slide, refresh=False):
        if slide.kind == "flow" or (slide.image.exists() and not refresh):
            return
        p = self.source
        dims = {"wide": (1280, 800), "tablet": (768, 900), "component": (1030, 1000), "focus": (768, 1050)}
        w, h = dims.get(slide.kind, (360, 780))
        p.set_viewport_size({"width": w, "height": h})
        theme = "dark" if slide.kind == "dark" else "light"
        p.goto(self.url(slide.source) + f"?chrome=0&theme={theme}", wait_until="load")
        p.add_style_tag(content=FONTS)
        p.evaluate(
            """async theme=>{
          document.documentElement.dataset.theme=theme;
          await document.fonts.ready;
          await Promise.all([...document.images].map(i=>i.decode()));
          if(!document.fonts.check('600 32px Fredoka') || !document.fonts.check('400 20px "DM Sans"')) throw Error('Missing font');
        }""",
            theme,
        )
        if slide.kind == "component":
            target = p.locator("#variants .ds-example__canvas").nth(slide.variant - 1)
            if not target.count():
                if slide.variant != 1:
                    raise ValueError(f"Missing component variant {slide.visual}")
                target = p.locator(".ds-anatomy__figure").first
        elif slide.kind == "focus":
            target = p.locator(slide.selector).first
        else:
            target = p
        target.screenshot(path=slide.image, animations="disabled", timeout=7000)

    def devices(self, slide, refresh=False):
        kind = "phone" if slide.kind in ("phone", "dark") else "browser"
        path = ASSETS / (slide.name + "-3d.png")
        if refresh or not path.exists():
            data = self.gpu.evaluate(
                "args=>stage.model(...args)", [kind, self.url(slide.image), -0.32 if kind == "phone" else -0.08]
            )
            save(data, path)

    def render(self, ep, refresh=False):
        self.props(refresh)
        for i, s in enumerate(ep.slides):
            self.capture(s, refresh)
            if not i or s.kind == "wide":
                self.devices(s, refresh)

    def swipes(self, ep):
        """Render eight in-between frames for each 300 ms transition at 30 Hz."""
        for i in range(1, len(ep.slides)):
            old = ep.cache / f"{i-1:02}.jpg"
            new = ep.cache / f'{i:02}{"-1" if ep.slides[i].kind=="flow" else ""}.jpg'
            hashes = hashlib.sha256(
                old.read_bytes() + new.read_bytes() + (CACHE / "stage.js").read_bytes()
            ).hexdigest()
            stamp = ep.cache / f"swipe-{i}.sha256"
            if (
                stamp.exists()
                and stamp.read_text() == hashes
                and all((ep.cache / f"swipe-{i}-{j}.jpg").exists() for j in range(1, 9))
            ):
                continue
            self.gpu.evaluate("args=>stage.pair(args)", [self.url(old), self.url(new)])
            for j in range(1, 9):
                save(self.gpu.evaluate("x=>stage.swipe(x)", j / 9), ep.cache / f"swipe-{i}-{j}.jpg")
            stamp.write_text(hashes)

    def frames(self, ep):
        page = self.deck
        page.goto(self.url(ep.folder / "slides.html") + "?slide=1")
        page.evaluate(
            "async()=>{await document.fonts.ready; await Promise.all([...document.images].map(i=>i.decode()))}"
        )
        for n, s in enumerate(ep.slides):
            page.evaluate("i=>show(i)", n)
            trouble = page.evaluate("""()=>[...document.querySelectorAll('section.active :is(h1,p,.step,.note,figure img)')].filter(el=>{
              const r=el.getBoundingClientRect();
              return r.left<0||r.top<0||r.right>1921||r.bottom>1081||el.scrollWidth>el.clientWidth+2;
            }).map(el=>el.textContent||el.src)""")
            if trouble:
                raise ValueError(f"Clipping on {ep.slug} slide {n+1} {trouble}")
            page.screenshot(path=ep.cache / f"{n:02}.jpg", quality=96)
            if s.kind == "flow":
                for phase in [1, 2]:
                    page.evaluate("p=>document.querySelector('.active').dataset.phase=p", phase)
                    page.screenshot(path=ep.cache / f"{n:02}-{phase}.jpg", quality=96)
                page.evaluate("()=>delete document.querySelector('.active').dataset.phase")
        page.set_viewport_size({"width": 480, "height": 270})
        page.evaluate("()=>{scale();show(0)}")
        page.screenshot(path=ep.folder / "poster.jpg", quality=92)
        page.set_viewport_size({"width": 1920, "height": 1080})
        page.evaluate("scale()")
