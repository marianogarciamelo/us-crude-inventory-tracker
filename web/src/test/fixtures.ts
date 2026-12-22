import { withChanges, type Observation, type WeeklyRow } from "../api";

export const obs = (period: string, value: number): Observation => ({ seriesCode: "WCESTUS1", period, value });

/** Four weeks, oldest first, with a high in the middle and the latest week down. */
export const sampleRows: WeeklyRow[] = withChanges([
  obs("2026-09-25", 427320),
  obs("2026-10-02", 430000),
  obs("2026-10-09", 415577),
  obs("2026-10-16", 412517),
]);
