"""Ottawa edition of the Event Page and Share sheet. All times are local."""
from share import STORY, LONG

PHOTO = '../../assets/carousels/'
URL = 'https://oggio.ca/e/animal-tales-storytime-916c11c7bf009a42'


def register(g):
    screen, add, mark = g['screen'], g['add'], g['wordmark']
    states = 'default visitor member shared sold-out cancelled finished not-found loading one-photo no-photo bare fully-populated long-title phone-action-bar error'.split()
    screen('event', 'page', 'Event page', states, route='/e/:slug', reqs=' '.join(f'L2-{n}' for n in range(293,303)),
           na={'empty':'An unknown address opens the not-found page.'})
    statuses = {'finished':'This event has finished', 'sold-out':'Sold out', 'cancelled':'Cancelled'}
    for state in states:
        member = state == 'member'
        bare = state == 'bare'
        title = LONG['title'] if state == 'long-title' else STORY['title']
        header = '<a href="../today/default.html">← Today</a>' if member else '<a href="../sign-in/default.html">Sign in</a><a class="btn btn--accent" href="../sign-up/default.html">Get your picks</a>'
        body = f'<header class="ep-row">{mark()}{header}</header>'
        if state in ('loading','not-found','error'):
            heading = {'loading':'Loading event…','not-found':"We can’t find that event",'error':'We couldn’t load this event. Please try again.'}[state]
            body += f'<h1>{heading}</h1><a href="../explore/default.html">Browse events</a>'
        else:
            if state == 'shared':
                body += '<p class="ep-banner">Maya shared this with you</p>'
            if state in statuses:
                body += f'<p class="ep-banner">{statuses[state]}</p>'
            photos = ''
            if state != 'no-photo' and not bare:
                thumbs = '' if state == 'one-photo' else ''.join(f'<button type="button" aria-pressed="{str(i==0).lower()}"><img src="{PHOTO}{img}.jpg" alt="{alt}"></button>' for i,(img,alt) in enumerate([('toddler','Story circle'),('crafts','Craft table'),('museum','Exhibit')]))
                photos = f'<div class="ep-gallery"><img src="{PHOTO}toddler.jpg" alt="Story circle">{thumbs}</div>'
            when = 'Sat 6 June · 11:00 AM – 11:45 AM' if state == 'finished' else STORY['when']
            facts = [('When',when), ('Where',STORY['where']), ('Price','Free')]
            if not bare:
                facts.insert(2, ('Ages','3–8 years'))
            summary = '' if bare else '<p>Meet the animals in three favourite picture books, then make a puppet to take home.</p>'
            score = '' if bare else '<p><b>92 / 100</b> · Last confirmed 13 June</p>'
            listing = '' if bare else '<a class="btn btn--accent" href="https://www.biblioottawalibrary.ca/">See it on the organiser’s site</a>'
            actions = f'<div class="ep-actions">{listing}<a class="btn" href="../../dialogs/event-share/default.html">Share</a></div>'
            calendar = '' if state in statuses else '<button class="btn" type="button">Add to calendar</button>'
            facts = ''.join(f'<dt>{label}</dt><dd>{value}</dd>' for label,value in facts)
            body += f"""<div class="ep-grid">{photos}<section><strong>Books · Ottawa</strong><h1>{title}</h1>
              {summary}<dl class="ep-facts">{facts}</dl>{score}{actions}{calendar}<button class="btn" type="button">Directions</button></section></div>"""
            callout = '<h2>Why it fits your family</h2><p>Ada loves animals. You can drive here in 12 minutes.</p>' if member else '<h2>Find your family’s next outing</h2><p>Get one or two local picks that fit your interests and schedule.</p><a class="btn btn--accent" href="../sign-up/default.html">Get your picks</a>'
            travel = '12 min drive from home · ' if member else ''
            details = '' if bare else f"""<div><h2>About</h2><p>Join the children’s librarian for stories, songs and a puppet workshop. Read along in English and French.</p>
              <h2>Good to know</h2><p>✓ Drop in without registering. &nbsp; ✓ Caregivers stay with children.</p>
              <h2>Getting there</h2><p>{travel}Use the entrance on Springfield Road. Bike racks are outside.</p>
              <h2>Other dates</h2><a class="btn" href="visitor.html">Sat 20 June · 11:00 AM</a></div>"""
            extra = '' if bare else '<h2>The Oggio score</h2><strong>92 / 100</strong><h2>Organiser</h2><p>Ottawa Public Library</p>'
            body += f'<div class="ep-grid">{details}<aside><div class="ep-invite">{callout}</div>{extra}</aside></div>'
            if not bare:
                body += '<h2>More like this nearby</h2><div class="ep-grid"><a class="ep-preview" href="one-photo.html">Animal crafts · 1 PM<br>Ottawa Art Gallery</a><a class="ep-preview" href="visitor.html">Storytelling picnic · Noon<br>Rideau Hall grounds</a></div>'
        add('event',state,'Ottawa · '+state.replace('-',' '),f'<main class="ep" id="main">{body}</main>')

    states = ['default','copied','clipboard-blocked','no-native-share']
    screen('event-share','dialog','Share this event',states,opens_from='event',reqs='L2-297 L2-302',
           na={'invalid':'The link is read-only.','busy':'The native share menu belongs to the device.'})
    for state in states:
        note = {'copied':'Link copied','clipboard-blocked':'Copy the selected link using your device’s copy command.','no-native-share':'More copies the link on this device.'}.get(state,'')
        add('event-share',state,'Share · '+state,f"""<main id="main" class="ep"><section class="ep-sheet" role="dialog" aria-labelledby="heading">
          <a href="../../pages/event/default.html" aria-label="Close" style="float:right">×</a><h1 id="heading">Share this event</h1>
          <div class="ep-preview"><img src="{PHOTO}toddler.jpg" alt=""><strong>Animal tales storytime</strong><p>Sat 13 June · 11 AM · Ottawa</p>oggio.ca</div>
          <div class="ep-row"><input readonly aria-label="Event link" value="{URL}"><a class="btn" href="copied.html">Copy</a></div><p role="status">{note}</p>
          <div class="ep-actions"><button type="button" class="btn">WhatsApp</button><a class="btn" href="../../pages/share/default.html">Email</a><a class="btn" href="copied.html">More</a></div>
          </section></main>""")

    states = 'default empty invalid saving saved failed stale unsaved-changes loading error'.split()
    screen('admin-event-details','page','Event details',states,route='/events/:id/details',opens_from='admin-events',reqs='L2-303 L2-304')
    for state in states:
        message = {'invalid':'Summary must be 400 characters or fewer.', 'saving':'Saving…','saved':'Details saved.', 'failed':'Save failed. Check your details and try again.', 'stale':'Someone changed this event. Reload before saving.', 'loading':'Loading…','error':'Could not load details. Reload to try again.'}.get(state,'')
        fields = [('Summary','Meet the animals in three favourite picture books.'),('About','Join the children’s librarian for stories and songs.'),('Good to know','Caregivers stay with children.'),('By car','Entrance on Springfield Road.'),('By bus','Use the library stop.'),('By bike','Racks outside.'),('Ages','3–8 years'),('Price note','Materials included'),('Organiser','Ottawa Public Library')]
        controls = ''.join(f'<label>{name}<textarea>{value if state!="empty" else ""}</textarea></label>' for name,value in fields)
        form = '' if state in ('loading','error') else f"""<fieldset {'disabled' if state=='saving' else ''}><label>Status<select><option>No banner</option><option>Sold out</option><option>Cancelled</option></select></label>{controls}
          <button type="button" class="btn btn--accent">Save details</button></fieldset>"""
        modal = '<section class="ep-sheet" role="alertdialog" aria-label="Discard unsaved changes?"><h2>Discard unsaved changes?</h2><button type="button" class="btn">Keep editing</button><button type="button" class="btn">Discard</button></section>' if state=='unsaved-changes' else ''
        add('admin-event-details', state, 'Event details · '+state, f"""<main class="ep ep-editor" id="main"><a href="../admin-events/default.html">← Events</a>
          <h1>Event details</h1><strong>Animal tales storytime</strong><p>Leave a field blank to remove it from the public page.</p><p role="status">{message}</p>{modal}{form}</main>""")
