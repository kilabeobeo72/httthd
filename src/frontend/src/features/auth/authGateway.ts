export type Session = { kind: 'normal' | 'restricted'; displayName: string; permissions: string[]; accountId?: string };

export interface AuthGateway {
  currentSession(): Promise<Session | null>;
  login(identifier: string, password: string, rememberSession: boolean): Promise<Session>;
  changePassword(currentPassword: string, newPassword: string): Promise<void>;
  logout(): Promise<void>;
}
