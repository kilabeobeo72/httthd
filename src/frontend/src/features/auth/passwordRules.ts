export type PasswordChecks = {
  length: boolean;
  upper: boolean;
  lower: boolean;
  digit: boolean;
  different: boolean;
};

export function passwordChecks(next: string, current: string): PasswordChecks {
  return {
    length: next.length >= 8,
    upper: /\p{Lu}/u.test(next),
    lower: /\p{Ll}/u.test(next),
    digit: /\p{Nd}/u.test(next),
    different: next.length > 0 && next !== current,
  };
}
