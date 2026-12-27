import { listSlug } from './ui-utils';

describe('listSlug', () => {
  it('converts a simple list name to a lowercase slug', () => {
    expect(listSlug('Blog')).toBe('blog');
  });

  it('removes diacritics and replaces separators with single dashes', () => {
    expect(listSlug('  Töö ja Äri / 2026! ')).toBe('too-ja-ari-2026');
  });

  it('returns an empty string for names without letters or numbers', () => {
    expect(listSlug('!!!')).toBe('');
  });
});
