"""The Oggio score: sample data, the mark and badge, and the concept page from Magic Patterns (design "Oggio Score")."""
from html import escape

MIN_SOURCES = 5
MIN_REASON = 20
HOLD = 15
FACTORS = [("What families say", 35), ("Made for children", 25), ("Value", 15), ("Runs as listed", 15), ("Easy to get to", 10)]
# tier: (verdict, short word, rule, meaning, example)
TIERS = {
    "favourite": ("Family favourite", "Favourite", "85 or more",
                  "Strong on every factor that matters to families. Eligible for the home page.", "91"),
    "worth": ("Worth the trip", "Worth it", "60 to 84",
              "A good day out with a catch or two — the breakdown says which.", "71"),
    "skip": ("Not for most", "Mixed", "Under 60",
             "We only pick it when it fits a family exactly, and say why.", "44"),
    "new": ("Not enough to score", "New", f"Fewer than {MIN_SOURCES} sources",
            "Too little evidence to be fair. We show “New”, never a guess.", "New"),
}


def data(sources, ratings, reasons, override=None, swing=None):
    """override is (score, reason, by, when). swing is (from, to, why): a nightly change of 15 or more, held for review."""
    return {"sources": sources, "ratings": ratings, "reasons": reasons, "override": override, "swing": swing,
            "at": "Today, 04:10"}


SCORES = {
    "seashore": data(31, (93, 92, 100, 95, 80), (
        "188 reviews; “the guide was brilliant with the little ones” comes up again and again.",
        "Nets and buckets provided, sessions pitched at ages 3–10.",
        "Free, run by a charity.",
        "Ran on 14 of 14 listed dates. Tide times checked for this Saturday.",
        "Seafront parking is busy in summer; bus 700 stops at the lagoon.")),
    "printmaking": data(18, (82, 90, 75, 85, 90), (
        "Mostly warm reviews; a few 2023 complaints about crowded sessions.",
        "Designed for families, child-height tables, aprons provided.",
        "£6 per child, materials included. Average for workshops nearby.",
        "Cancelled once last year for staff illness.",
        "Two minutes from Hove station, step-free entrance."),
        override=(88, "Museum now caps sessions at 12 families — the crowding complaints are out of date. Visited 7 June.",
                  "Tom Okafor", "8 Jun")),
    "dino": data(23, (94, 96, 88, 90, 70), (
        "212 reviews across Google and Mumsnet; parents mention “kept both kids busy” 41 times.",
        "Trail designed for ages 4–10, buggy-friendly path, picnic stops every 400m.",
        "£4 per child, adults free. Cheaper than similar trails within 30 minutes.",
        "Ran on all 9 listed dates last season. Organiser confirmed this weekend.",
        "Free parking fills by 11:00. Bus 78 stops 600m away, hourly on Sundays.")),
    "bats": data(11, (70, 80, 95, 60, 70), (
        "Parents love it; some say it ran late for under-5s.",
        "Bat detectors for children, gentle pace.",
        "£2 suggested donation.",
        "Two of eight walks called off for weather last year.",
        "Park gates close at dusk — entry from Preston Road only.")),
    "lego": data(3, (80, 90, 100, 70, 85), (
        "Only 2 reviews so far.",
        "Library listing says ages 4–8.",
        "Free.",
        "New this term — no run history yet.",
        "City centre, near Churchill Square buses.")),
    "cinema": data(19, (50, 55, 60, 40, 70), (
        "Recent reviews mention two rained-off screenings with no refunds.",
        "Films are family picks, but starts at 19:30 — late for young children.",
        "£8 per person, children included.",
        "3 of the last 7 screenings were cancelled on the day.",
        "On the seafront, but no parking at the lawns."),
        swing=(71, 53, "Six new reviews about rained-off screenings and refunds since Tuesday.")),
    "beach": data(9, (85, 80, 100, 90, 85), (
        "Families like that children get their own litter pickers.",
        "Fine for ages 5 and up; under-5s need a hand.",
        "Free.",
        "Monthly, and has run every month this year.",
        "Meets by the West Pier, close to buses.")),
    "farm": data(14, (88, 95, 85, 90, 60), (
        "“Best thing we did all half term” — 9 of 14 reviews mention the goats.",
        "Built around young children: feeding, petting, a small play area.",
        "£3 per child, adults free.",
        "Open as listed every weekend.",
        "Down a single-track lane; parking fills by 10:30.")),
    "lanterns": data(0, (0, 0, 0, 0, 0), (
        "No reviews yet.", "No listing details yet.", "Price not listed.", "First time running.", "Venue not confirmed.")),
    "original": data(12, (90, 85, 70, 95, 85), (
        "Families who went last year call the matinee a warm holiday tradition.",
        "A 90-minute afternoon concert; best from age 5.",
        "From $16.37 a seat, the same for children.",
        "The listing was confirmed by the venue this week.",
        "On a streetcar route, with paid parking nearby.")),
}


def engine(d):
    """Fixed weights, half rounds up. Same ratings in, same score out."""
    return (sum(weight * rating for (_, weight), rating in zip(FACTORS, d["ratings"])) + 50) // 100


def enough(d):
    return d["sources"] >= MIN_SOURCES


def tier_of(score, sources):
    if sources < MIN_SOURCES:
        return "new"
    return "favourite" if score >= 85 else "worth" if score >= 60 else "skip"


def shown(d):
    """What families see: the override, else the last score that went live, else the engine's."""
    if d["override"]:
        return d["override"][0]
    return d["swing"][0] if d["swing"] else engine(d)


def tier(d):
    return tier_of(shown(d), MIN_SOURCES if d["override"] else d["sources"])


def mark(name, size=""):
    """The ring is the Oggio mark. What sits in the middle is the verdict."""
    middle = {"favourite": '<circle class="score-mark__dot" cx="50" cy="50" r="17"/>',
              "worth": '<circle class="score-mark__dot" cx="50" cy="50" r="15"/>',
              "skip": '<rect class="score-mark__dot" x="33" y="44" width="34" height="12" rx="6"/>',
              "new": ""}[name]
    cls = f"score-mark score-mark--{name}" + (f" score-mark--{size}" if size else "")
    return (f'<svg class="{cls}" aria-hidden="true" viewBox="0 0 100 100">'
            f'<circle class="score-mark__ring" cx="50" cy="50" r="41.5"/>{middle}</svg>')


def badge(score, name, *, small=False, word=False):
    """Mark and number, the way the score sits on a card. Screen readers hear the verdict as well."""
    verdict, short = TIERS[name][:2]
    if name == "new":
        text = 'New<span class="sr-only">: not enough to score yet</span>'
    else:
        text = f'<span class="sr-only">Oggio score </span>{score}'
        text += "" if word else f'<span class="sr-only">, {verdict}</span>'
    label = f'<span class="score-badge__word">{short if name != "new" else "Not enough to score"}</span>' if word else ""
    if word and name == "new":
        text, label = "New", '<span class="sr-only">: not enough to score yet</span>'
    return (f'<span class="score-badge{" score-badge--sm" if small else ""}">{mark(name, "sm" if small else "")}'
            f'<b>{text}</b>{label}</span>')


STEPS = [
    ("Gather the evidence", "Organiser listings, public reviews, venue facts, past run dates and Oggio families’ "
                            "check-ins. Each is a source."),
    ("AI rates each factor", "A model reads the sources and rates five factors from 0 to 100, with a one-line reason "
                             "for each that an admin can check."),
    ("The engine weighs them", "The C# scoring engine combines the ratings with fixed weights. Same ratings, same "
                               "score — no model decides the final number."),
    ("An admin can override", "In the admin app, anyone on the team can set a different score with a reason. The "
                              "engine’s score is kept, and they can revert."),
]
RULES = [
    ("The AI rates, the engine decides", "The model only rates factors. The final number comes from fixed C# weights, "
                                         "so it can be tested and explained."),
    ("Every override has a reason", "Admins can’t change a score without writing why. Families see “Reviewed by "
                                    "Oggio” and that reason."),
    ("The engine’s score is never lost", "Overrides sit on top. The admin app shows both numbers, and any admin can revert."),
    ("Organisers can’t buy a score", "Paid listings and partnerships aren’t inputs. An organiser can ask for a review, "
                                     "not a number."),
    ("No guesses on thin evidence", "Under five sources, the event shows “New”. A score has to be earned."),
    ("Scores move with the evidence", "The engine re-scores nightly. A big swing — 15 points or more — goes to an admin "
                                      "before it goes live."),
]
CODE = '''<b>public sealed class</b> ScoringEngine
{
    <b>public</b> EventScore Score(FactorRatings ai, Override? manual)
    {
        <i>// An admin’s number always wins, and is kept beside the engine’s.</i>
        <b>if</b> (manual <b>is not null</b>) <b>return</b> EventScore.Overridden(manual, Compute(ai));

        <b>if</b> (ai.Sources &lt; 5) <b>return</b> EventScore.NotEnough(ai.Sources);

        <b>return</b> Compute(ai);
    }

    <i>// Same ratings in, same score out. The AI never picks the number.</i>
    <b>static</b> EventScore Compute(FactorRatings ai) =&gt;
        EventScore.FromEngine(Math.Round(
            ai.Reviews     * 0.35 +
            ai.MadeForKids * 0.25 +
            ai.Value       * 0.15 +
            ai.Reliability * 0.15 +
            ai.Access      * 0.10));
}'''
AHEAD = [("Twilight bat walk, Preston Park", "Tue 17", 74, "worth"), ("Storytime &amp; Lego club", "Wed 18", 0, "new"),
         ("Outdoor cinema, Hove Lawns", "Fri 20", 52, "skip")]


def register(screen, add, icon, wordmark):
    def i(name):
        return icon(name, "icon icon--sm")

    def hero(state):
        dino = SCORES["dino"]
        sources = 3 if state == "new" else dino["sources"]
        name = tier_of(engine(dino), sources)
        source = (f'{i("user-check")}Set by the Oggio team · engine said 78' if state == "overridden" else
                  f'{i("cpu")}Only {sources} sources so far · we score from {MIN_SOURCES}' if name == "new" else
                  f'{i("cpu")}Scored by the Oggio engine from {sources} sources · updated this morning')
        return f'''<section class="concept__hero">
    <div>
      <h1>One number for “is it any good for kids?”</h1>
      <p class="concept__lead">The Oggio score rates every event from 0 to 100. AI reads the reviews, listings and venue facts and rates each thing families care about. Our C# scoring engine weighs those ratings into one score, the same way every time. And when the machine gets it wrong, someone on the Oggio team can set it right.</p>
    </div>
    <div class="score-card">
      <p class="score-card__value">{mark(name, "xl")}<span><span class="sr-only">Oggio score </span>{"New" if name == "new" else engine(dino)}</span></p>
      <p class="score-card__verdict">{TIERS[name][0]}</p>
      <p class="text-muted">Dinosaur trail at Stanmer Park</p>
      <p class="score-card__source">{source}</p>
    </div>
  </section>'''

    steps = "".join(f'<li><span aria-hidden="true">{n}</span><div><b>{title}</b><p>{body}</p></div></li>'
                    for n, (title, body) in enumerate(STEPS, 1))
    dino = SCORES["dino"]
    factors = ""
    for (label, weight), rating, reason in zip(FACTORS, dino["ratings"], dino["reasons"]):
        level = "favourite" if rating >= 85 else "worth" if rating >= 60 else "skip"
        factors += f'''<li>
        <div class="score-factor__head"><p><b>{label}</b> <span>{weight}% of the score</span></p><b class="score-factor__rating">{rating}</b></div>
        <div class="score-factor__bar score-factor__bar--{level}" role="img" aria-label="{rating} out of 100" style="--value: {rating}%"><span></span></div>
        <p class="score-factor__why">{reason}</p>
      </li>'''
    verdicts = "".join(
        f'<tr><td>{mark(name, "lg")}</td><th scope="row">{verdict}<small>shown as {example}</small></th>'
        f'<td>{rule}</td><td>{meaning}</td></tr>'
        for name, (verdict, _, rule, meaning, example) in TIERS.items())
    ahead = "".join(f'<li><span><b>{title}</b><small>{when}</small></span>{badge(score, name, small=True)}</li>'
                    for title, when, score, name in AHEAD)
    rules = "".join(f'<div><dt>{title}</dt><dd>{body}</dd></div>' for title, body in RULES)
    rest = f'''<section class="concept__band">
    <div class="concept__split">
      <div>
        <h2>How a score is made</h2>
        <ol class="concept-steps">{steps}</ol>
      </div>
      <figure class="concept-code">
        <figcaption><b>ScoringEngine.cs</b><span>Oggio.Scoring</span></figcaption>
        <pre tabindex="0" aria-label="ScoringEngine.cs"><code>{CODE}</code></pre>
      </figure>
    </div>
  </section>
  <section class="concept__split concept__split--lead">
    <div>
      <h2>What goes into {engine(dino)}</h2>
      <p class="concept__lead">Five factors, weighted by how much they decide a family’s day. Tap the score anywhere in Oggio and this is what opens.</p>
      <p class="hint">{i("sparkles")}Reasons are written by AI from the sources, and checked when an admin reviews the score.</p>
    </div>
    <ul class="score-factors">{factors}</ul>
  </section>
  <section class="concept__block">
    <h2>Four verdicts, one mark</h2>
    <p class="concept__lead">The ring is the Oggio mark. What sits in the middle is how families felt — readable at 16px on a list, without the number.</p>
    <table class="concept-verdicts">
      <thead><tr><th scope="col">Mark</th><th scope="col">Verdict</th><th scope="col">When</th><th scope="col">What it means</th></tr></thead>
      <tbody>{verdicts}</tbody>
    </table>
  </section>
  <section class="concept__band">
    <div class="concept__block">
      <h2>Where families see it</h2>
      <div class="concept-places">
        <figure>
          <div class="concept-pick">
            <div class="concept-pick__photo"><img src="../../assets/admin/d1.jpg" alt="Families walking the woodland dinosaur trail">
              <span class="concept-pick__score">{badge(91, "favourite", word=True)}</span></div>
            <div class="concept-pick__body"><p>Dinosaur trail at Stanmer Park</p>
              <p class="cluster text-muted"><span>{i("clock")}11:45 – 14:00</span><span>{i("map-pin")}Stanmer Park</span></p></div>
          </div>
          <figcaption>Today’s pick: the verdict word sits beside the number.</figcaption>
        </figure>
        <div>
          <figure>
            <ul class="concept-list">{ahead}</ul>
            <figcaption>Ahead and Plans: mark and number only.</figcaption>
          </figure>
          <figure>
            <div class="concept-reviewed">
              <div class="cluster cluster--between">{badge(88, "favourite", word=True)}<span class="score-reviewed">{i("user-check")}Reviewed by Oggio</span></div>
              <p>“The 2023 reviews were about the old venue. We visited the new one in May.”</p>
            </div>
            <figcaption>When the team overrides a score, families see that a person set it, and why.</figcaption>
          </figure>
        </div>
      </div>
    </div>
  </section>
  <section class="concept__split concept__split--lead">
    <h2>The rules we hold it to</h2>
    <dl class="concept-rules">{rules}</dl>
    <p class="concept__foot">Oggio score · concept v1 · weights and thresholds to be tuned once 500 events are scored</p>
  </section>'''

    states = {"default": "the engine’s score", "overridden": "set by the Oggio team", "new": "not enough sources to score"}
    screen("score-concept", "page", "Oggio score · concept", list(states), route="",
           reqs="L2-078 L2-082 L2-083 L2-087 L2-088 L2-089 L2-120 L2-121 L2-122 L2-123 L2-124 L2-125 L2-126 L2-127 L2-133",
           na={"loading": "A static explainer. Nothing loads after the page.",
               "empty": "A static explainer with no collection.",
               "error": "A static explainer. No request can fail."})
    for state, what in states.items():
        add("score-concept", state, f"The Oggio score concept: how a score is made, shown with {escape(what)}",
            f'''<div class="concept">
<header class="concept__top">{wordmark("lg")}<span>Concept · the Oggio score</span></header>
<main id="main">
  {hero(state)}
  {rest}
</main>
</div>''')
