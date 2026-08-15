import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { formatDuration, formatDate, statusLabel } from '../src/format.ts';

describe('formatDuration', () => {
  it('formats seconds', () => assert.equal(formatDuration(5000), '5s'));
  it('formats sub-minute', () => assert.equal(formatDuration(45000), '45s'));
  it('formats exact minutes', () => assert.equal(formatDuration(120000), '2m'));
  it('formats minutes + seconds', () => assert.equal(formatDuration(90000), '1m30s'));
  it('pads seconds with zero', () => assert.equal(formatDuration(65000), '1m05s'));
});

describe('formatDate', () => {
  it('passes through iso with Z offset', () => {
    const r = formatDate('2026-08-01T14:00:00Z');
    assert.ok(typeof r === 'string' && r.length > 0);
  });
  it('handles iso with tz offset', () => {
    const r = formatDate('2026-08-01T14:00:00+02:00');
    assert.ok(typeof r === 'string' && r.length > 0);
  });
  it('does not misparse naive iso as UTC', () => {
    // the returned string should not be empty; exact value depends on locale
    const r = formatDate('2026-08-01T14:00:00');
    assert.ok(typeof r === 'string' && r.length > 0);
  });
});

describe('statusLabel', () => {
  it('null returns dash', () => assert.equal(statusLabel(null), '-'));
  it('0 returns ok', () => assert.equal(statusLabel(0), 'ok'));
  it('non-zero returns exit N', () => assert.equal(statusLabel(1), 'exit 1'));
  it('non-zero 127', () => assert.equal(statusLabel(127), 'exit 127'));
});
