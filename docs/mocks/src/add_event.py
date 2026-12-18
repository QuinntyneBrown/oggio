"""Manual events, L2-369. Share the generation sheet with Event Images."""
from admin import button, path


def register(group, shell):
    def page(state):
        def go(label, target):
            return button(label, path("add-event", target), "btn btn--accent" if label == "Publish" else "btn")

        def field(label, value="", kind="text"):
            return f'<label>{label}<input class="input" type="{kind}" value="{value if state != "default" else ""}"></label>'

        photo = '<img src="../../assets/carousels/crafts.jpg" alt="Colourful paper crafts" width="180">'
        if state == "published":
            return shell("events", f'<section class="card">{photo}<h1>Family print workshop is live</h1>'
                         + button("View on oggio.ca", "../event/default.html") + go("Add another", "default") + '</section>')
        notice = {"errors": "Finish these to publish — choose an area and describe the cover.",
                  "error": "Upload failed. Choose a JPEG or PNG and try again.",
                  "duplicate": "Family print workshop is already listed. Open it or carry on if this is different.",
                  "loading": "Uploading photo…", "saved": "Draft saved. Only admins can see it."}.get(state, "")
        photos = go("Upload photos", "loading") + button("Generate", path("generate-image", "default", "dialogs"))
        if state != "default":
            photos += photo + field("Alt text", "" if state == "errors" else "Colourful paper crafts") + '<p>Cover · Generated</p>' + go("Remove", "default")
        body = button("Events", path("events")) + '<header class="adm-heading adm-pair"><h1>Add event</h1></header>'
        if notice:
            body += f'<p role="status">{notice}</p>'
        body += '<div class="manual-layout"><div>'
        for title, content in [
            ("Start from a listing", "<p>Paste a link from the catalogue to reuse its details, or fill in the form below.</p>" + field("Listing link (optional)") + go("Fill in", "filled")),
            ("The basics", field("Title", "Family print workshop") + field("Activity", "Crafts") + field("Organiser", "City Museum") + field("One-line summary", "Print a card together.") + field("Description")),
            ("Photos", photos),
            ("When", field("Date", "2027-06-12", "date") + field("Starts", "10:00", "time") + field("Ends", "11:00", "time") + field("Repeats", "Just once")),
            ("Where", field("Venue", "City Museum") + field("Address and postal code") + field("Area", "" if state == "errors" else "Toronto") + field("Indoors or out", "Indoors")),
            ("Who and how much", field("From age", "3") + field("To age", "12") + field("Price (CAD)", "0") + field("Booking or info link", "https://museum.example/workshop"))]:
            body += f'<section class="card"><h2>{title}</h2>{content}</section>'
        preview = "Add a title and photo to preview your event." if state == "default" else photo + "<h3>Family print workshop</h3>12 Jun · City Museum · Free"
        status = {"default": "11 things to finish", "errors": "2 things to finish", "loading": "Uploading…"}.get(state, "Ready to publish")
        footer = (f'<footer class="adm-pending"><p>{status}</p><div>' + go("Save draft", "saved")
                  + go("Publish", "errors" if state in ("default", "errors") else "published") + "</div></footer>")
        return shell("events", body + f'</div><aside class="card" aria-label="Family preview"><h2>Preview</h2>{preview}</aside></div>', footer=footer)

    group("add-event", "Add event", "L2-369", {s: page(s) for s in
          ("default", "filled", "duplicate", "errors", "loading", "error", "saved", "published")},
          route="/events/new", origin="events", na={"empty": "The default state is the empty form."})
