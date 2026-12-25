import { UserError } from '../userError';
export type CustomerStatus = 'Active' | 'Suspended';

export type CustomerItem = {
  id: string;
  code: string;
  name: string;
  taxCode: string;
  address: string | null;
  representative: string | null;
  contactEmail: string | null;
  contactPhone: string | null;
  status: CustomerStatus;
  ownerAccountId: string;
  ownerFullName?: string | null;
  ownerUserName: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  version: number;
};

export type CustomerPage = {
  items: CustomerItem[];
  page: number;
  pageSize: number;
  totalCount: number;
};

export type CustomerListQuery = {
  page?: number;
  pageSize?: number;
  search?: string;
  status?: 'all' | 'active' | 'suspended';
};

export type CustomerInputData = {
  name: string;
  taxCode: string;
  address: string;
  representative: string;
  contactEmail: string;
  contactPhone: string;
};

export type UpdateCustomerData = CustomerInputData & {
  version: number;
};

export type CustomerAuditItem = {
  id: string;
  occurredAtUtc: string;
  actorAccountId: string | null;
  actorDisplayName?: string | null;
  actorUserName: string | null;
  targetType: string | null;
  targetId: string | null;
  action: string;
  before: string | null;
  after: string | null;
  reason: string | null;
};

export class CustomerApiError extends UserError {
  readonly code?: string;
  readonly fields?: Record<string, string>;
  readonly status?: number;

  constructor(message: string, code?: string, fields?: Record<string, string>, status?: number) {
    super(message);
    this.name = 'CustomerApiError';
    this.code = code;
    this.fields = fields;
    this.status = status;
  }
}

export interface CustomerGateway {
  list(query?: CustomerListQuery): Promise<CustomerPage>;
  get(id: string): Promise<CustomerItem>;
  create(data: CustomerInputData): Promise<CustomerItem>;
  update(id: string, data: UpdateCustomerData): Promise<CustomerItem>;
  suspend(id: string, reason?: string): Promise<CustomerItem>;
  reactivate(id: string, reason: string): Promise<CustomerItem>;
  listAudit?(customerId: string): Promise<CustomerAuditItem[]>;
}
