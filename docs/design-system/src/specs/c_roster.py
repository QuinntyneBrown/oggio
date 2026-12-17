"""Components extracted from the Admin roster mocks. Specimens are lifted from the built mocks."""
import re
import sys
from pathlib import Path

from mockparts import part

sys.path.insert(0, str(Path(__file__).resolve().parent))
from c_imports import BUTTON_KEYS, DEF, FOCUS, HOVER, MUTED, MUTED_SURFACE, ON_SURFACE, RING, RING_PAGE, TEXT, a11y  # noqa: E402

PAGE = "pages/admin-admins/"


def adm(markup):
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%">{markup}</div>'


def members(*items):
    return adm(f'<ul class="adm-list">{"".join(items)}</ul>')


def wide(markup):
    """The row's columns need room; a narrow box scrolls instead of squeezing them."""
    return f'<div style="width: 100%; overflow-x: auto"><div style="min-width: 52rem">{markup}</div></div>'


# ------------------------------------------------------------- member row ----
OWNER, EDITOR = part(PAGE + "default", "adm-member", 1), part(PAGE + "default", "adm-member", 2)
INVITED = part(PAGE + "default", "adm-member", 4)
LABELS = part(PAGE + "default", "adm-labels")
READONLY = part(PAGE + "read-only", "adm-readonly")
SHARE = part(PAGE + "manual", "adm-share")
ROW_CODE = """<li class="adm-member">
  <div class="adm-identity"><span aria-hidden="true" class="adm-avatar">TO</span>
    <div><b>Tom Okafor</b><small>tom@oggio.ca</small></div></div>
  <span>Editor</span>
  <small><span class="adm-last">Last signed in: </span>2 hours ago</small>
  <div class="adm-tools"><button type="button" class="adm-text adm-remove">Remove</button></div>
</li>"""

member_row = {
    "slug": "member-row",
    "name": "Member row",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "One person who can sign in to Admin: who they are, their role, when they last signed in and what an owner can do.",
    "native": "<code>&lt;li&gt;</code>",
    "overview": '<p>Use on the Admins page. The list is composed in <a href="../patterns/tables.html">Data tables and lists</a>.</p>',
    "anatomy": {"figure": wide(members(EDITOR)), "parts": [("Identity", "Initials, name and email."), ("Role", "Owner, Editor or an Invited flag."),
                                                    ("Time", "Last sign-in or invite date."), ("Actions", "Remove, or Resend and Cancel invite.")]},
    "variants": [
        {"html": members(OWNER, EDITOR, INVITED), "caption": "Owner (cannot be removed), editor and an invitation.", "code": ROW_CODE},
        {"title": "Column labels", "html": adm(LABELS), "caption": "Shown from 992px."},
        {"title": "Read only", "html": adm(READONLY), "caption": "Editors see why there are no actions."},
        {"title": "Share the address", "html": adm(SHARE), "caption": "When the invite must be sent by hand."},
    ],
    "sizes": {"na": "One size."},
    "states": {"note": "Forced with <code>data-state</code> on the text button.", "columns": [DEF, HOVER, FOCUS],
               "rows": [("Remove", wide(members(EDITOR.replace("<button ", "<button {s} ", 1))))]},
    "responsive": ["Below 992px: identity and role on one line, time and actions beneath, and the time carries its own label.",
                   "From 992px: four columns under Person, Role and Last signed in."],
    "theming": "Rows are separated by hairlines; Remove takes the danger colour.",
    "themes": members(EDITOR, INVITED),
    "a11y": a11y("A list. The column labels are <code>aria-hidden</code> because each value reads on its own.",
                 "Each row reads name, email, role and time. Remove relies on its row, so name the person in the confirmation.",
                 [TEXT, MUTED, ("Remove", "--color-danger-fg", "--color-bg-canvas", 4.5), RING_PAGE], keys=BUTTON_KEYS, focus=RING,
                 touch="Text buttons are at least 48px tall."),
    "content": ["“(you)” marks your own row.", "“Owner can’t be removed”.", "“Cancel invite”, not “Delete”."],
    "dos": [
        (members(OWNER), "Say why an action is missing.", members(OWNER.replace("Owner can’t be removed", "")), "An empty space looks like a fault."),
        (members(INVITED), "Offer Resend with an open invite.", members(re.sub(r"<button[^>]*>Resend</button>", "", INVITED)),
         "Only cancelling leaves no way to nudge."),
    ],
    "code": ROW_CODE,
    "classes": [(".adm-member", "A row."), (".adm-identity", "Avatar, name, email."), (".adm-tools", "Actions."), (".adm-text", "A text button."),
                (".adm-readonly / .adm-share", "Notes above the list.")],
    "sources": [PAGE + s for s in ("default", "read-only", "single", "manual")],
}

# ------------------------------------------------------------ role choice ----
ROLES = part("dialogs/admin-invite/default", "adm-roles")
ROLES_CODE = """<fieldset class="adm-roles">
  <legend>Role</legend>
  <label><input type="radio" name="role" value="Editor" checked>
    <span><b>Editor</b><small>Manages event images and picks the home page event.</small></span></label>
  <label><input type="radio" name="role" value="Owner">
    <span><b>Owner</b><small>Everything an editor can do, plus inviting and removing admins.</small></span></label>
</fieldset>"""

role_choice = {
    "slug": "role-choice",
    "name": "Role choice",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Choose what a person may do, with each role's powers written under it.",
    "native": "<code>&lt;fieldset&gt;</code> of radios",
    "overview": "<p>Use in the invite dialog. The same cards choose a carousel's kind and size.</p>",
    "anatomy": {"figure": adm(ROLES), "parts": [("Legend", "What is being chosen."), ("Card", "Radio, name and consequence.")]},
    "variants": [{"html": adm(ROLES), "caption": "Editor is preselected.", "code": ROLES_CODE}],
    "sizes": {"na": "One size."},
    "states": {"na": "Native radios: checked, focus and disabled are the browser's."},
    "responsive": ["One column at every width."],
    "theming": "The chosen card takes the surface and an accent ring.",
    "themes": adm(ROLES),
    "a11y": a11y("A fieldset with a legend.", "Each radio is named by its card's title and description.", [ON_SURFACE, MUTED_SURFACE, TEXT],
                 keys=[("<kbd>Tab</kbd>", "Moves into the group."), ("Arrow keys", "Change the choice.")], focus="The browser's ring on the radio.",
                 touch="The whole card is the target."),
    "content": ["Describe what the role can do, not who it is for."],
    "dos": [
        (adm(ROLES), "Preselect the smaller role.", adm(ROLES.replace(" checked", "")), "No default invites granting Owner by accident."),
        (adm(ROLES), "Spell out each role's powers.", adm(re.sub(r"<small>.*?</small>", "", ROLES)), "“Owner” alone does not say it can remove people."),
    ],
    "code": ROLES_CODE,
    "classes": [(".adm-roles", "The group.")],
    "sources": ["dialogs/admin-invite/default"],
}

COMPONENTS = [member_row, role_choice]
