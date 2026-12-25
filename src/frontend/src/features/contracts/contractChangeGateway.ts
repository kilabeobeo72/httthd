import { workflowGateway, workflowRequest, type Approval } from '../workflow/workflowGateway';
import type { ContractItem, ContractStatus } from './contractGateway';

export type ContractChangeType = 'ContractAddendum' | 'ContractCancellation';

export type ServiceChange = {
  serviceCode: string;
  serviceName: string | null;
  unit: string;
  unitPrice: number | null;
  addsService: boolean;
};

export type ContractChangeInput = {
  requestedDate: string;
  endDate: string | null;
  paymentTerms: string | null;
  services: ServiceChange[];
  reason: string | null;
};

export type ContractChangeItem = ContractChangeInput & {
  id: string;
  contractId: string;
  contractCode: string;
  code: string;
  documentType: ContractChangeType;
  ownerAccountId: string;
  status: ContractStatus;
  version: number;
  onHold: boolean;
  effectiveDate: string | null;
  currencyCode: string;
  contractStartDate: string;
  contractEndDate: string;
  contractPaymentTerms: string;
  contractServiceTerms: string;
};

const segment = (type: ContractChangeType) => type === 'ContractAddendum' ? 'addenda' : 'cancellations';
const route = (type: ContractChangeType, id: string) => `/api/contract-${segment(type)}/${id}`;

export const contractChangeTitle = (type: ContractChangeType) =>
  type === 'ContractAddendum' ? 'Phụ lục hợp đồng' : 'Yêu cầu hủy hợp đồng';

export const contractChangeGateway = {
  list: (contractId: string) => workflowRequest<ContractChangeItem[]>(`/api/contracts/${contractId}/changes`),
  get: (type: ContractChangeType, id: string) => workflowRequest<ContractChangeItem>(route(type, id)),
  create: (contractId: string, type: ContractChangeType, input: ContractChangeInput, key: string) =>
    workflowRequest<ContractChangeItem>(`/api/contracts/${contractId}/${segment(type)}`, 'POST', input, key),
  update: (type: ContractChangeType, id: string, input: ContractChangeInput, version: number) =>
    workflowRequest<ContractChangeItem>(route(type, id), 'PUT', { ...input, version }),
  revise: (id: string) => workflowRequest<ContractItem>(`/api/contracts/${id}/revisions`, 'POST'),
};

function approvalGateway(type: ContractChangeType) {
  return {
    ...workflowGateway,
    history: (id: string) => workflowRequest<Approval<ContractChangeItem>[]>(`${route(type, id)}/approval-history`),
    submit: (id: string, documentVersion: number, key: string) =>
      workflowRequest<Approval<ContractChangeItem>>(`${route(type, id)}/submit`, 'POST', { documentVersion }, key),
  };
}

export const contractChangeApprovals = {
  ContractAddendum: approvalGateway('ContractAddendum'),
  ContractCancellation: approvalGateway('ContractCancellation'),
};
