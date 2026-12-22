import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  fetchWeekly,
  formatChange,
  formatPeriod,
  formatValue,
  presetRange,
  withChanges,
  type Observation,
} from "./api";

const obs = (period: string, value: number): Observation => ({ seriesCode: "WCESTUS1", period, value });

describe("formatValue", () => {
  it("adds thousands separators", () => {
    expect(formatValue(431234)).toBe("431,234");
    expect(formatValue(1234567)).toBe("1,234,567");
  });

  it("leaves small numbers alone", () => {
    expect(formatValue(0)).toBe("0");
    expect(formatValue(999)).toBe("999");
  });
});

describe("formatChange", () => {
  it("prefixes increases with +", () => {
    expect(formatChange(567)).toBe("+567");
    expect(formatChange(1234)).toBe("+1,234");
  });

  it("uses a real minus sign (U+2212) for decreases", () => {
    expect(formatChange(-1234)).toBe("−1,234");
  });

  it("shows no sign for zero", () => {
    expect(formatChange(0)).toBe("0");
  });

  it("shows an em dash when there is no previous week", () => {
    expect(formatChange(null)).toBe("—");
  });
});

describe("formatPeriod", () => {
  it("formats an ISO date as Mon D, YYYY", () => {
    expect(formatPeriod("2026-12-11")).toBe("Dec 11, 2026");
  });

  it("does not shift the day in timezones west of UTC", () => {
    // Test env runs in America/New_York; parsing as local midnight-UTC would show Dec 31.
    expect(formatPeriod("2027-01-01")).toBe("Jan 1, 2027");
  });
});

describe("withChanges", () => {
  it("returns an empty list for no rows", () => {
    expect(withChanges([])).toEqual([]);
  });

  it("gives the first row a null change", () => {
    expect(withChanges([obs("2026-10-02", 424134)])).toEqual([{ ...obs("2026-10-02", 424134), change: null }]);
  });

  it("matches Core's ChangeCalculator: this week minus last week", () => {
    const rows = withChanges([
      obs("2026-09-18", 426398),
      obs("2026-09-25", 427320),
      obs("2026-10-02", 424134),
    ]);

    expect(rows.map((r) => r.change)).toEqual([null, 922, -3186]);
  });

  it("keeps the original fields and does not mutate the input", () => {
    const input = [obs("2026-10-02", 1), obs("2026-10-09", 3)];
    const copy = structuredClone(input);

    const rows = withChanges(input);

    expect(input).toEqual(copy);
    expect(rows[1]).toEqual({ seriesCode: "WCESTUS1", period: "2026-10-09", value: 3, change: 2 });
  });
});

describe("presetRange", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date("2026-12-22T15:00:00Z"));
  });
  afterEach(() => vi.useRealTimers());

  it.each([
    ["3M", "2026-09-22"],
    ["6M", "2026-06-22"],
    ["1Y", "2025-12-22"],
    ["5Y", "2021-12-22"],
  ] as const)("%s starts that many months before today with no end", (preset, from) => {
    expect(presetRange(preset)).toEqual({ preset, from });
  });

  it("All has no bounds", () => {
    expect(presetRange("All")).toEqual({ preset: "All" });
  });

  it("uses the user's local date in the evening west of UTC", () => {
    // 21:30 on Dec 21 in New York is already Dec 22 in UTC.
    vi.setSystemTime(new Date("2026-12-22T02:30:00Z"));

    expect(presetRange("3M").from).toBe("2026-09-21");
  });

  it("clamps to the last day of a shorter month", () => {
    vi.setSystemTime(new Date("2026-05-31T15:00:00Z"));

    expect(presetRange("3M").from).toBe("2026-02-28");
  });
});

describe("fetchWeekly", () => {
  const fetchMock = vi.fn<typeof fetch>();

  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal("fetch", fetchMock);
  });
  afterEach(() => vi.unstubAllGlobals());

  const ok = (body: unknown) => new Response(JSON.stringify(body), { status: 200 });

  it("calls the weekly endpoint with no query string when unbounded", async () => {
    fetchMock.mockResolvedValue(ok([]));

    await fetchWeekly();

    expect(fetchMock).toHaveBeenCalledWith("http://localhost:5054/api/crude/weekly");
  });

  it("passes from and to as query params", async () => {
    fetchMock.mockResolvedValue(ok([]));

    await fetchWeekly("2026-01-01", "2026-06-30");

    expect(fetchMock).toHaveBeenCalledWith("http://localhost:5054/api/crude/weekly?from=2026-01-01&to=2026-06-30");
  });

  it("sends only the bound that is given", async () => {
    fetchMock.mockResolvedValue(ok([]));

    await fetchWeekly(undefined, "2026-06-30");

    expect(fetchMock).toHaveBeenCalledWith("http://localhost:5054/api/crude/weekly?to=2026-06-30");
  });

  it("returns the parsed rows", async () => {
    const rows = [obs("2026-10-02", 424134)];
    fetchMock.mockResolvedValue(ok(rows));

    await expect(fetchWeekly()).resolves.toEqual(rows);
  });

  it("throws with status and body on an error response", async () => {
    fetchMock.mockResolvedValue(new Response("'from' must be on or before 'to'", { status: 400 }));

    await expect(fetchWeekly("2026-02-01", "2026-01-01")).rejects.toThrow(
      "API returned 400: 'from' must be on or before 'to'",
    );
  });

  it("throws with just the status when the error body is empty", async () => {
    fetchMock.mockResolvedValue(new Response("", { status: 500 }));

    await expect(fetchWeekly()).rejects.toThrow(/^API returned 500$/);
  });

  it("lets network failures propagate", async () => {
    fetchMock.mockRejectedValue(new TypeError("Failed to fetch"));

    await expect(fetchWeekly()).rejects.toThrow("Failed to fetch");
  });
});
