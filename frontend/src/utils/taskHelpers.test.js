import { describe, expect, it } from 'vitest';
import {
  formatShortDate,
  formatStatusLabel,
  getPriorityTagClass,
  getStatusTagClass,
  toDateInputValue,
} from './taskHelpers';

describe('taskHelpers', () => {
  it('formats status labels cleanly', () => {
    expect(formatStatusLabel('Pending')).toBe('Pending');
    expect(formatStatusLabel('InProgress')).toBe('In Progress');
    expect(formatStatusLabel('Completed')).toBe('Completed');
    expect(formatStatusLabel('')).toBe('—');
  });

  it('maps status and priority tag classes', () => {
    expect(getStatusTagClass('Completed')).toBe('status-tag--success');
    expect(getStatusTagClass('InProgress')).toBe('status-tag--info');
    expect(getStatusTagClass('Pending')).toBe('status-tag--warning');

    expect(getPriorityTagClass('Critical')).toBe('status-tag--danger');
    expect(getPriorityTagClass('High')).toBe('status-tag--warning');
    expect(getPriorityTagClass('Medium')).toBe('status-tag--info');
    expect(getPriorityTagClass('Low')).toBe('status-tag--neutral');
  });

  it('formats dates and date-input values safely', () => {
    expect(formatShortDate(null)).toBe('—');
    expect(toDateInputValue(null)).toBe('');
    expect(toDateInputValue('invalid-date')).toBe('');
    expect(toDateInputValue('2027-04-09T00:00:00Z')).toBe('2027-04-09');
  });
});
