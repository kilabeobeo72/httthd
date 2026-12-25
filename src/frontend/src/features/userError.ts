// Only locally translated errors are safe to display.
export class UserError extends Error {}

export function errorText(cause: unknown, fallback = 'Không thể xử lý yêu cầu.') {
  return cause instanceof UserError ? cause.message : fallback;
}
