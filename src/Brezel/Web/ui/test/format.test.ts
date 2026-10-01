import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { formatDuration, formatDate, statusLabel } from '../src/format.ts';

process.env.TZ = 'Europe/Berlin';

describe('formatDuration', () => {
  it('formats seconds', () => assert.equal(formatDuration(5000), '5s'));
  it('formats sub-minute', () => assert.equal(formatDuration(45000), '45s'));
  it('formats exact minutes', () => assert.equal(formatDuration(120000), '2m'));
  it('formats minutes + seconds', () => assert.equal(formatDuration(90000), '1m30s'));
  it('pads seconds with zero', () => assert.equal(formatDuration(65000), '1m05s'));
});

describe('formatDate', () => {
  it('shows UTC in local time', () =>
    assert.equal(formatDate('2026-08-01T14:00:00.0143067+00:00'), '2026-08-01 16:00'));
  it('winter time', () =>
    assert.equal(formatDate('2026-12-01T23:30:00Z'), '2026-12-02 00:30'));
  it('no offset is already local', () =>
    assert.equal(formatDate('2026-08-01T14:00:00'), '2026-08-01 14:00'));
});

describe('statusLabel', () => {
  it('null returns dash', () => assert.equal(statusLabel(null), '-'));
  it('0 returns ok', () => assert.equal(statusLabel(0), 'ok'));
  it('non-zero returns exit N', () => assert.equal(statusLabel(1), 'exit 1'));
  it('non-zero 127', () => assert.equal(statusLabel(127), 'exit 127'));
});
