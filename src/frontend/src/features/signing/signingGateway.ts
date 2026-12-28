import { workflowRequest } from '../workflow/workflowGateway';

export type SigningStatusValue =
  | 'NotRequested'
  | 'WaitingToSend'
  | 'Signing'
  | 'Signed'
  | 'Failed'
  | 'Cancelled';

export type SigningSession = {
  id: string;
  code: string;
  documentType: string;
  documentId: string;
  documentCode: string;
  documentVersion: number;
  documentStatus: string;
  customerName: string | null;
  ownerAccountId: string;
  requestedById: string;
  requestedByName: string;
  signerName: string;
  signerEmail: string;
  providerCode: string;
  externalTransactionId: string | null;
  signingUrl: string | null;
  status: string;
  failureReason: string | null;
  cancelReason: string | null;
  payloadFileName: string;
  payloadSha256: string;
  signedArtifactHash: string | null;
  attemptCount: number;
  version: number;
  createdAtUtc: string;
  updatedAtUtc: string;
  sentAtUtc: string | null;
  completedAtUtc: string | null;
  issuanceId: string | null;
  issuanceNumber: string | null;
};

export type SigningSessionPage = {
  items: SigningSession[];
  page: number;
  pageSize: number;
  totalCount: number;
};

export type EligibleSigningDocument = {
  documentType: string;
  documentId: string;
  documentCode: string;
  documentVersion: number;
  documentStatus: string;
  summary: string;
  customerName: string | null;
  latestSigningStatus: string | null;
  latestSigningSessionId: string | null;
  issuanceNumber: string | null;
};

export type DocumentIssuance = {
  id: string;
  issuanceNumber: string;
  documentType: string;
  documentId: string;
  documentCode: string;
  documentVersion: number;
  customerName: string | null;
  ownerAccountId: string;
  signingSessionId: string;
  signingSessionCode: string;
  providerCode: string;
  signerName: string;
  signerEmail: string;
  issuedById: string;
  issuedByName: string;
  issuedAtUtc: string;
  artifactFileName: string;
  artifactContentType: string;
  artifactSizeBytes: number;
  artifactSha256: string;
  notes: string | null;
  version: number;
};

export type DocumentIssuancePage = {
  items: DocumentIssuance[];
  page: number;
  pageSize: number;
  totalCount: number;
};

export const signingStatusLabel: Record<string, string> = {
  NotRequested: 'Chưa gửi ký',
  WaitingToSend: 'Chờ gửi ký',
  Signing: 'Đang ký',
  Signed: 'Ký thành công',
  Failed: 'Ký thất bại',
  Cancelled: 'Đã hủy ký',
};

export const signingDocumentTypeLabel: Record<string, string> = {
  Contract: 'Hợp đồng',
  ContractAddendum: 'Phụ lục hợp đồng',
  PaymentStatement: 'Bảng thanh toán',
  PaymentAdjustment: 'Điều chỉnh thanh toán',
};

const base = import.meta.env.VITE_API_BASE_URL ?? '';

export const signingGateway = {
  eligible: () => workflowRequest<EligibleSigningDocument[]>('/api/signing-sessions/eligible'),
  listSessions: (
    page = 1,
    filters: { documentType?: string; documentId?: string; status?: string; search?: string } = {}
  ) => {
    const params = new URLSearchParams({ page: String(page), pageSize: '20' });
    if (filters.documentType) params.set('documentType', filters.documentType);
    if (filters.documentId) params.set('documentId', filters.documentId);
    if (filters.status) params.set('status', filters.status);
    if (filters.search) params.set('search', filters.search);
    return workflowRequest<SigningSessionPage>(`/api/signing-sessions?${params.toString()}`);
  },
  getSession: (id: string) => workflowRequest<SigningSession>(`/api/signing-sessions/${id}`),
  createSession: (
    input: {
      documentType: string;
      documentId: string;
      signerName: string;
      signerEmail: string;
    },
    key: string
  ) => workflowRequest<SigningSession>('/api/signing-sessions', 'POST', input, key),
  dispatchSession: (id: string) =>
    workflowRequest<SigningSession>(`/api/signing-sessions/${id}/dispatch`, 'POST', {}),
  retrySession: (
    id: string,
    input: { version: number; signerName?: string; signerEmail?: string },
    key: string
  ) => workflowRequest<SigningSession>(`/api/signing-sessions/${id}/retry`, 'POST', input, key),
  cancelSession: (id: string, input: { version: number; reason: string }, key: string) =>
    workflowRequest<SigningSession>(`/api/signing-sessions/${id}/cancel`, 'POST', input, key),
  simulateCallback: (
    id: string,
    input: { version: number; outcome: 'Signed' | 'Failed' | 'Cancelled'; failureReason?: string }
  ) => workflowRequest<SigningSession>(`/api/signing-sessions/${id}/simulate-callback`, 'POST', input),
  listIssuances: (
    page = 1,
    filters: { documentType?: string; documentId?: string; search?: string } = {}
  ) => {
    const params = new URLSearchParams({ page: String(page), pageSize: '20' });
    if (filters.documentType) params.set('documentType', filters.documentType);
    if (filters.documentId) params.set('documentId', filters.documentId);
    if (filters.search) params.set('search', filters.search);
    return workflowRequest<DocumentIssuancePage>(`/api/issuances?${params.toString()}`);
  },
  getIssuance: (id: string) => workflowRequest<DocumentIssuance>(`/api/issuances/${id}`),
  issueDocument: (input: { signingSessionId: string; notes?: string }, key: string) =>
    workflowRequest<DocumentIssuance>('/api/issuances', 'POST', input, key),
  downloadIssuanceUrl: (id: string, preview = false) =>
    `${base}/api/issuances/${id}/download${preview ? '?preview=true' : ''}`,
};

export type SigningGateway = typeof signingGateway;
