import { workflowRequest, workflowGateway, type Approval } from '../workflow/workflowGateway';

export type PriceList = {
  id: string; code: string; scopeCode?: string; customerId: string | null; contractId: string | null; serviceId: string;
  serviceCode: string; serviceName: string; unit: string; unitPrice: string; taxRate: string;
  effectiveFrom: string; effectiveTo: string; revision: number; supersedesId: string | null;
  usedInPayment: boolean; status: string; ownerAccountId: string; createdAtUtc: string; updatedAtUtc: string; version: number;
};
export type Volume = {
  id: string; code: string; scopeCode?: string; contractId: string; customerId: string; serviceId: string; serviceCode: string;
  serviceName: string; unit: string; quantity: string; periodStart: string; periodEnd: string; sourceDocument: string | null;
  status: string; confirmedBy: string | null; confirmedAtUtc: string | null; lockedBy: string | null;
  lockedAtUtc: string | null; reservedPaymentId: string | null; ownerAccountId: string; createdAtUtc: string;
  updatedAtUtc: string; version: number;
};
export type Page<T> = { items: T[]; page: number; pageSize: number; totalCount: number };
export type PriceInput = {
  customerId?: string | null; contractId?: string | null; serviceId?: string | null; serviceCode: string;
  serviceName: string; unit: string; unitPrice: string; taxRate: string; effectiveFrom: string; effectiveTo: string;
  supersedesId?: string | null; version?: number;
};
export type VolumeInput = {
  contractId: string; serviceId?: string | null; serviceCode: string; serviceName: string; unit: string;
  quantity: string; periodStart: string; periodEnd: string; sourceDocument?: string | null; version?: number;
};

export const pricingGateway = {
  prices: (page = 1, search = '') => workflowRequest<Page<PriceList>>(`/api/pricelists?page=${page}&pageSize=15&search=${encodeURIComponent(search)}`),
  getPrice: (id: string) => workflowRequest<PriceList>(`/api/pricelists/${id}`),
  createPrice: (input: PriceInput) => workflowRequest<PriceList>('/api/pricelists', 'POST', input),
  updatePrice: (id: string, input: PriceInput) => workflowRequest<PriceList>(`/api/pricelists/${id}`, 'PUT', input),
  options: (path: string, search: string) => workflowRequest<Option[]>(`/api/${path}?search=${encodeURIComponent(search)}`),
  operators: (id: string) => workflowRequest<Operator[]>(`/api/volumes/assignments/${id}`),
  assign: (id: string, accountId: string, assigned: boolean) =>
    workflowRequest<Operator[]>(`/api/volumes/assignments/${id}`, 'PUT', { accountId, assigned }),
  submitPrice: (id: string, version: number, key: string) => workflowRequest<Approval<unknown>>(`/api/pricelists/${id}/submit`, 'POST', { version }, key),
  volumes: (page = 1, contractId = '') => workflowRequest<Page<Volume>>(`/api/volumes?page=${page}&pageSize=15${contractId ? `&contractId=${encodeURIComponent(contractId)}` : ''}`),
  getVolume: (id: string) => workflowRequest<Volume>('/api/volumes/' + id),
  createVolume: (input: VolumeInput) => workflowRequest<Volume>('/api/volumes', 'POST', input),
  updateVolume: (id: string, version: number, input: VolumeInput) => workflowRequest<Volume>(`/api/volumes/${id}`, 'PUT', { ...input, version }),
  unconfirmVolume: (id: string, version: number) => workflowRequest<Volume>(`/api/volumes/${id}/unconfirm`, 'POST', { version }),
  confirmVolume: (id: string, version: number) => workflowRequest<Volume>(`/api/volumes/${id}/confirm`, 'POST', { version }),
  lockVolume: (id: string, version: number) => workflowRequest<Volume>(`/api/volumes/${id}/lock`, 'POST', { version }),
  reopenVolume: (id: string, version: number) => workflowRequest<Volume>(`/api/volumes/${id}/reopen`, 'POST', { version }),
};

export type Option = { id: string; code: string; name: string };
export type Operator = { id: string; fullName: string; userName: string; assigned: boolean };
export const priceApproval = {
  ...workflowGateway,
  history: (id: string) => workflowRequest<Approval<unknown>[]>(`/api/pricelists/${id}/approval-history`),
  submit: pricingGateway.submitPrice,
};
