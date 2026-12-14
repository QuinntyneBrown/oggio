/** Only this vocabulary and numeric counts are supplied as model context. */
const vocabulary = {
  Music:
    'music|concert|concerts|choir|opera|orchestra|piano|jazz|symphony|recital|band|blues|karaoke|songs|singing|open mic|dj|musique|chanson|orchestre|chorale',
  Books: 'reading|literary|books|book|storytime|storytimes|story time|author|poetry|writing|novel',
  'Arts & crafts':
    'art|arts|craft|crafts|pottery|crochet|knitting|watercolour|painting|makers|gallery|workshop|atelier|peinture|galerie|exposition|embroidery|drawing|origami',
  Shows:
    'theatre|theater|comedy|performance|improv|ballet|musical|drama|stage|puppets|show|shows|opera|spectacle|spectacles|comedie|cirque',
  Films: 'film|films|movies|movie|cinema|screening|documentary',
  Games: 'game|games|chess|cards|puzzle|board games|lego|mahjong|gaming|trivia',
  'Science & tech':
    'science|stem|astronomy|robotics|engineering|coding|computer|tech|technology|experiment|planetarium',
  Sports:
    'sport|sports|soccer|basketball|gym|badminton|volleyball|tennis|pickleball|football|hockey|shinny|cricket|sportive|sportif|patinage|natation|swimming|swim|skating|skate',
  'Fitness & dance':
    'exercise|running|walking|cycle|cycling|fitness class|yoga|pilates|dance|dancing|zumba|aquafit|hiit|strength|salsa|tai chi|qigong|meditation|cardio|breakdancing',
  Outdoors:
    'outdoor|outdoors|birds|birding|nature|garden|gardening|forest|trail|wildlife|hike|hiking',
  'Food & markets':
    'food|cooking|baking|market|markets|tasting|culinary|farmers|bazaar|craft fair|marche de noel|marches|foire',
  Family:
    'family|families|kids|children|child|toddler|baby|preschool|playground|caregiver|storytime|storytimes',
  Community:
    'community|festival|festivals|history|museum|heritage|neighbourhood|fair|conversation|holiday|parade|fete|noel|musee|histoire',
};

export type Topic = keyof typeof vocabulary;
export const topics = Object.keys(vocabulary) as Topic[];

export function fold(text: string) {
  return text
    .normalize('NFKD')
    .replace(/\p{M}/gu, '')
    .toLowerCase()
    .replace(/[^\p{L}\p{N}]+/gu, ' ')
    .trim();
}

const patterns = topics.map((name) => ({
  name,
  pattern: new RegExp('(?:^| )(' + vocabulary[name] + ')(?: |$)'),
}));

export function classify(text: string): Topic[] {
  return patterns.filter(({ pattern }) => pattern.test(text)).map(({ name }) => name);
}

// Make common word forms equivalent without turning a specific genre into every event in its category.
const variants = [
  'swim swimming swims pool aquatic pools natation',
  'skate skating skates patinage',
  'movie movies film films cinema',
  'song songs singing',
  'craft crafts crafting',
  'concert concerts gig gigs',
  'dance dances dancing',
  'library libraries',
  'book books',
  'storytime storytimes',
  'game games gaming',
  'theatre theater theatres theaters',
  'bike biking cycling bicycle',
  'market markets marche marches',
  'child children kids kid family families toddler toddlers preschool',
  'outdoor outdoors',
  'hiking hike hikes',
  'paint painting paintings',
  'workshops workshop',
  'show shows spectacle spectacles',
  'festival festivals',
  'food foodie',
  'run running',
  'basketball hoops',
  'hockey shinny',
].map((group) => group.split(' '));
const synonyms = new Map(variants.flatMap((group) => group.map((word) => [word, group] as const)));

export function contains(haystack: string, term: string): boolean {
  return (synonyms.get(term) ?? [term]).some(
    (word) =>
      haystack.includes(' ' + word + ' ') ||
      (!synonyms.has(term) && word.length >= 4 && haystack.includes(' ' + word)),
  );
}
