/** A one-off plan made from an outing. Its times carry the household's own offset. */
export interface TodayPlan {
  id: string;
  title: string;
  venue: string;
  date: string;
  start: string;
  end: string;
  eventId: string;
}
