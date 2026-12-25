import { UserError } from '../userError';
export type RoleItem = {
  id: string;
  code: string;
  name: string;
  description: string;
  isSystem: boolean;
  permissions: string[];
  userCount: number;
};

export type PermissionItem = {
  code: string;
  name: string;
  module: string;
  requiresContext: boolean;
};

export type CreateRoleData = {
  code: string;
  name: string;
  description?: string;
};

export type UpdateRoleData = {
  name: string;
  description?: string;
};

export class RoleApiError extends UserError {
  constructor(
    message: string,
    public readonly status: number,
    public readonly code?: string,
    public readonly fields?: Record<string, string>,
  ) {
    super(message);
    this.name = 'RoleApiError';
  }
}

export interface RoleGateway {
  listRoles(): Promise<RoleItem[]>;
  getRole(id: string): Promise<RoleItem>;
  listPermissions(): Promise<PermissionItem[]>;
  createRole(data: CreateRoleData): Promise<RoleItem>;
  updateRole(id: string, data: UpdateRoleData): Promise<RoleItem>;
  assignPermissions(id: string, permissions: string[]): Promise<void>;
  assignUserRoles(userId: string, roles: string[]): Promise<void>;
}
