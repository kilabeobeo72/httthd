import { UserError } from '../userError';
export type ContractStatus =
  | 'Draft'
  | 'RevisionRequested'
  | 'Submitted'
  | 'Rejected'
  | 'Approved'
  | 'Active'
  | 'Cancelled'
  | 'Expired';

export type ContractItem = {
  id: string;
  code: string;
  customerId: string;
  customerCode: string;
  customerName: string;
  startDate: string; // yyyy-MM-dd
  endDate: string;   // yyyy-MM-dd
  value: number;
  currencyCode: string;
  paymentTerms: string;
  serviceTerms: string;
  paymentPeriods: number;
  status: ContractStatus;
  onHold: boolean;
  ownerAccountId: string;
  ownerFullName?: string | null;
  ownerUserName: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  version: number;
  revisedFrom?: ContractVersionLink | null;
  revisedBy?: ContractVersionLink | null;
  effectiveFrom?: string | null;
  effectiveTo?: string | null;
  effectivePaymentTerms?: string | null;
};

export type ContractVersionLink = { id: string; code: string };

export type ContractPage = {
  items: ContractItem[];
  page: number;
  pageSize: number;
  totalCount: number;
};

export type ContractListQuery = {
  page?: number;
  pageSize?: number;
  search?: string;
  customerId?: string;
  status?: string;
};

export type CurrencyItem = {
  code: string;
  name: string;
};

export type ContractInputData = {
  customerId: string;
  startDate: string;
  endDate: string;
  value: string | number;
  currencyCode: string;
  paymentTerms: string;
  serviceTerms: string;
  paymentPeriods: string | number;
};

export type UpdateContractData = Omit<ContractInputData, 'customerId'> & {
  customerId?: string;
  version: number;
};

export type AttachmentItem = {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedAtUtc: string;
  uploadedByAccountId: string;
  uploadedByUserName: string | null;
  paperVersion?: number | null;
};

export class ContractApiError extends UserError {
  readonly code?: string;
  readonly fields?: Record<string, string>;
  readonly status?: number;

  constructor(message: string, code?: string, fields?: Record<string, string>, status?: number) {
    super(message);
    this.name = 'ContractApiError';
    this.code = code;
    this.fields = fields;
    this.status = status;
  }
}

export interface ContractGateway {
  listCurrencies(): Promise<CurrencyItem[]>;
  list(query?: ContractListQuery): Promise<ContractPage>;
  get(id: string): Promise<ContractItem>;
  create(data: ContractInputData): Promise<ContractItem>;
  update(id: string, data: UpdateContractData): Promise<ContractItem>;
  listAttachments(contractId: string): Promise<AttachmentItem[]>;
  uploadAttachment(contractId: string, file: File, paperVersion?: number): Promise<AttachmentItem>;
  replaceAttachment(contractId: string, fileId: string, file: File): Promise<AttachmentItem>;
  deleteAttachment(contractId: string, fileId: string): Promise<void>;
  downloadAttachmentUrl(contractId: string, fileId: string): string;
}
