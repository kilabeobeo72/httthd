import { UserError } from '../userError';
export type UserListItem = {
  id: string;
  userName: string;
  email: string;
  fullName: string;
  citizenId: string;
  phoneNumber: string;
  status: 'Active' | 'Locked';
  requiresPasswordChange: boolean;
  isAdmin: boolean;
  roles: string[];
  createdAtUtc: string;
};

export type UserPage = {
  items: UserListItem[];
  page: number;
  pageSize: number;
  totalCount: number;
};

export type UserListQuery = {
  page?: number;
  pageSize?: number;
  search?: string;
  status?: 'active' | 'locked' | 'all';
  role?: string;
};

export type CreateUserData = {
  userName: string;
  email: string;
  fullName: string;
  citizenId: string;
  phoneNumber: string;
  password?: string;
};

export type FieldErrors = Record<string, string>;

export class UserApiError extends UserError {
  constructor(
    message: string,
    public readonly code?: string,
    public readonly fields?: FieldErrors,
    public readonly status?: number,
  ) {
    super(message);
    this.name = 'UserApiError';
  }
}

export interface UserGateway {
  list(query?: UserListQuery): Promise<UserPage>;
  create(data: CreateUserData): Promise<UserListItem>;
  resetPassword(id: string, newPassword?: string): Promise<void>;
  lock(id: string, reason: string): Promise<void>;
  unlock(id: string, reason?: string): Promise<void>;
}
