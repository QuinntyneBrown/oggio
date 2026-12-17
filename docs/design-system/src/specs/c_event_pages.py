"""Event-specific components shared by complete and sparse pages."""
from mockparts import part

COMPONENTS = []
for slug, name, css, source, purpose, access, anatomy in [
    ('photo-gallery','Photo gallery','ep-gallery','pages/event/default','Lead with one clear view of the event. Only show thumbnails when a choice exists.','Name each thumbnail from the photo description. Use aria-pressed to identify the active image.', ['Cover','Thumbnail buttons']),
    ('fact-list','Fact list','ep-facts','pages/event/default','Pair each known fact with its label. Omit both halves of any missing fact.','Keep each term directly before its description in a definition list.', ['Term','Description']),
    ('status-banner','Status banner','ep-banner','pages/event/sold-out','Explain a booking restriction before the family acts. Omit the banner for upcoming events.','Write the state in words so colour is never the only signal.', ['Status']),
    ('event-share-sheet','Event share sheet','ep-sheet','dialogs/event-share/default','Let the visitor preview and send a clean event link. Keep the URL selectable when copying fails.','Label the modal with its heading. Escape closes it and restores focus to Share.', ['Heading and close','Preview','Address and actions']),
    ('link-preview','Link preview card','ep-preview','dialogs/event-share/default','Show the event as it will appear in a message. Fall back to local time and place when there is no summary.','Read title, description and domain once. A repeated decorative image uses empty alt text.', ['Image','Event title','Description and domain']),
    ('phone-action-bar','Phone action bar','ep-actions','pages/event/phone-action-bar','Keep Share and the organiser action within reach. Leave room below the content for the fixed bar.','Use separate controls. Let their labels wrap at large text sizes.', ['Organiser link','Share']),
]:
    html = part(source, css)
    demo = '<div class="ep" style="padding:1rem;max-width:32rem">'+html+'</div>'
    interactive = slug in ('event-share-sheet','photo-gallery','phone-action-bar')
    COMPONENTS.append(dict(slug=slug,name=name,group='Oggio',lead=purpose,native=html.split(' ')[0][1:],overview='<p>'+purpose+'</p>',
        anatomy=dict(figure=demo,callouts=[(12,round(100*(i+.5)/len(anatomy))) for i in range(len(anatomy))],
                     parts=[(label,access if i==0 else purpose) for i,label in enumerate(anatomy)]),
        variants=[dict(html=demo,caption=purpose,code=html)],sizes=dict(note='Fills the available column.',html=demo),
        states=dict(note=access,columns=[('Default','')],rows=[(name,demo)]),
        responsive=['Below 768px use the full content width. Let long text wrap.','From 992px the page pairs the gallery with the event facts.'],
        theming='Use the surrounding surface and its semantic foreground in both themes.',themes=demo,
        tokens=['--color-bg-surface','--color-fg-default','--color-focus-ring']+(['--art-event-cover','--size-event-thumb'] if slug=='photo-gallery' else []),
        a11y=dict(role=access,keys=[('Tab','Visits controls in reading order.'),('Enter','Activates the focused control.')] if interactive else [],
                  focus='Keep the focus ring visible.' if interactive else 'Static content.',labelling=access,contrast=[('Text','--color-fg-default','--color-bg-surface',4.5)],
                  motion='No automatic motion.',touch='Use 44px targets for actions.' if interactive else 'No touch target.'),
        content=[purpose,access],dos=[(demo,purpose,'<p>—</p>','Avoid placeholder content for missing facts.')],
        code=html,classes=[('.'+css,purpose)],sources=[source],drift=''))
