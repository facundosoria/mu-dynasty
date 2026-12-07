import { buildDownloadFile, buildNewsSummary, seededFaker } from './index';

describe('test data factories', () => {
  it('overrides only the given fields', () => {
    const summary = buildNewsSummary({ featured: false });

    expect(summary).toEqual({ ...buildNewsSummary(), featured: false });
  });

  it('returns a fresh object on every call', () => {
    expect(buildNewsSummary().cover).not.toBe(buildNewsSummary().cover);
  });

  it('repeats its random values between runs', () => {
    expect(seededFaker().string.alpha(8)).toBe(seededFaker().string.alpha(8));
    expect(buildDownloadFile().sha256).toMatch(/^[0-9a-f]{64}$/);
  });
});
