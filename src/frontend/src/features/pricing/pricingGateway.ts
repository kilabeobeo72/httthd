import { workflowRequest } from '../workflow/workflowGateway';

export type PriceList = {
  id: string; code: string; customerId: string | null; contractId: string | null; serviceId: string;
  serviceCode: string; serviceName: string; unit: string; unitPrice: string; taxRate: string;
  effectiveFrom: string; effectiveTo: string; revision: number; supersedesId: string | null;
  usedInPayment: boolean; status: string; ownerAccountId: string; createdAtUtc: string; updatedAtUtc: string; version: number;
};
export type Volume = {
  id: string; code: string; contractId: string; customerId: string; serviceId: string; serviceCode: string;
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
  prices: (search = '', page = 1, pageSize = 20) => workflowRequest<Page<PriceList>>(`/api/pricelists?page=${page}&pageSize=${pageSize}&search=${encodeURIComponent(search)}`),
  getPrice: (id: string) => workflowRequest<PriceList>(`/api/pricelists/${id}`),
  createPrice: (input: PriceInput) => workflowRequest<PriceList>('/api/pricelists', 'POST', input),
  updatePrice: (id: string, input: PriceInput) => workflowRequest<PriceList>(`/api/pricelists/${id}`, 'PUT', input),
  submitPrice: (id: string, version: number, key: string) => workflowRequest(`/api/pricelists/${id}/submit`, 'POST', { version }, key),
  volumes: (contractId = '', page = 1, pageSize = 20) => workflowRequest<Page<Volume>>(`/api/volumes?page=${page}&pageSize=${pageSize}${contractId ? `&contractId=${encodeURIComponent(contractId)}` : ''}`),
  createVolume: (input: VolumeInput) => workflowRequest<Volume>('/api/volumes', 'POST', input),
  updateVolume: (id: string, version: number, input: VolumeInput) => workflowRequest<Volume>(`/api/volumes/${id}`, 'PUT', { ...input, version }),
  confirmVolume: (id: string, version: number) => workflowRequest<Volume>(`/api/volumes/${id}/confirm`, 'POST', { version }),
  lockVolume: (id: string, version: number) => workflowRequest<Volume>(`/api/volumes/${id}/lock`, 'POST', { version }),
  reopenVolume: (id: string, version: number) => workflowRequest<Volume>(`/api/volumes/${id}/reopen`, 'POST', { version }),
};
