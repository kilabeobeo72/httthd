import { describe, expect, it } from 'vitest';
import { passwordChecks } from './passwordRules';

describe('passwordChecks', () => {
  it('requires length, upper/lowercase, a digit and a different current password', () => {
    expect(passwordChecks('Abcdefg1', 'Abcdefg1')).toEqual({
      length: true,
      upper: true,
      lower: true,
      digit: true,
      different: false,
    });
    expect(passwordChecks('abc', 'Oldpass1')).toEqual({
      length: false,
      upper: false,
      lower: true,
      digit: false,
      different: true,
    });
  });
  it('accepts Vietnamese uppercase and lowercase letters', () => {
    expect(passwordChecks('Đổimới123', 'Oldpass1')).toEqual({
      length: true, upper: true, lower: true, digit: true, different: true,
    });
  });
  it('accepts Unicode decimal digits like the API', () => {
    expect(passwordChecks('Abcdefg٤', 'Oldpass1').digit).toBe(true);
  });
});
