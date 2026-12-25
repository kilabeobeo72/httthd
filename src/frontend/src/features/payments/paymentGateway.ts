import { workflowGateway, workflowRequest, type Approval } from '../workflow/workflowGateway';

export type PaymentLine = {
  id: string;
  order: number;
  serviceCode: string;
  serviceName: string;
  unit: string;
  isRequired: boolean;
  isIncluded: boolean;
  priceVersion: string;
  volumeRevision: string;
  originalQuantity: string;
  originalUnitPrice: string;
  quantity: string;
  unitPrice: string;
  taxRate: string;
  net: string;
  tax: string;
  total: string;
};
export type Cancellation = {
  id: string;
  code: string;
  originalPaymentId: string;
  ownerAccountId: string;
  reason: string;
  status: string;
  version: number;
};
export type Payment = {
  id: string;
  code: string;
  contractId: string;
  contractCode: string;
  customerName: string;
  ownerAccountId: string;
  kind: string;
  originalId: string | null;
  replacedById: string | null;
  openChangeId: string | null;
  sourceSnapshotId: string;
  periodStart: string;
  periodEnd: string;
  currencyCode: string;
  net: string;
  tax: string;
  total: string;
  status: string;
  signingStatus: string;
  version: number;
  reconciledVersion: number | null;
  reason: string | null;
  lines: PaymentLine[];
  cancellations: Cancellation[];
};
export type PaymentPage = { items: Payment[]; page: number; pageSize: number; totalCount: number };
export type PaymentEdit = {
  version: number;
  reason: string;
  lines: Pick<PaymentLine, 'id' | 'quantity' | 'unitPrice' | 'isIncluded'>[];
};
export type BillingPreview = {
  sourceSnapshotId: string;
  currencyCode: string;
  lines: PaymentLine[];
  net: string;
  tax: string;
  total: string;
};

export const paymentGateway = {
  list: (page: number, search: string) =>
    workflowRequest<PaymentPage>(
      `/api/payments?${new URLSearchParams({ page: String(page), search })}`
    ),
  get: (id: string) => workflowRequest<Payment>(`/api/payments/${id}`),
  preview: (input: { contractId: string; periodStart: string; periodEnd: string }) =>
    workflowRequest<BillingPreview>(`/api/payments/source?${new URLSearchParams(input)}`),
  create: (input: { contractId: string; periodStart: string; periodEnd: string }, key: string) =>
    workflowRequest<Payment>('/api/payments', 'POST', input, key),
  update: (id: string, input: PaymentEdit, key: string) =>
    workflowRequest<Payment>(`/api/payments/${id}/lines`, 'PUT', input, key),
  reconcile: (id: string, version: number, key: string) =>
    workflowRequest<Payment>(`/api/payments/${id}/reconcile`, 'POST', { version }, key),
  adjust: (id: string, version: number, reason: string, key: string) =>
    workflowRequest<Payment>(`/api/payments/${id}/adjustments`, 'POST', { version, reason }, key),
  cancel: (id: string, version: number, reason: string, key: string) =>
    workflowRequest<Cancellation>(
      `/api/payments/${id}/cancellations`,
      'POST',
      { version, reason },
      key
    ),
  cancellation: (id: string) => workflowRequest<Cancellation>(`/api/payment-cancellations/${id}`),
  updateCancellation: (id: string, version: number, reason: string, key: string) =>
    workflowRequest<Cancellation>(
      `/api/payment-cancellations/${id}`,
      'PUT',
      { version, reason },
      key
    ),
};

export function paymentApprovalGateway(cancellation = false) {
  const path = cancellation ? '/api/payment-cancellations' : '/api/payments';
  return {
    ...workflowGateway,
    history: (id: string) => workflowRequest<Approval<unknown>[]>(`${path}/${id}/approval-history`),
    submit: (id: string, documentVersion: number, key: string) =>
      workflowRequest<Approval<unknown>>(`${path}/${id}/submit`, 'POST', { documentVersion }, key),
  };
}

// Keep API decimal strings exact, including values beyond Number's safe precision.
export function formatDecimal(value: string, minimumFraction = 0): string {
  const [whole, fraction = ''] = value.split('.');
  return `${whole.replace(/\B(?=(\d{3})+(?!\d))/g, '.')}${fraction || minimumFraction ? `,${fraction.padEnd(minimumFraction, '0')}` : ''}`;
}

export const paymentStatus: Record<string, string> = {
  Draft: 'Bản nháp',
  InReview: 'Đang duyệt',
  Submitted: 'Đang duyệt',
  Approved: 'Đã duyệt',
  Active: 'Đang hiệu lực',
  Expired: 'Hết hiệu lực',
  Rejected: 'Đã từ chối',
  RevisionRequested: 'Yêu cầu chỉnh sửa',
  Cancelled: 'Đã hủy',
  NotRequested: 'Chưa yêu cầu ký',
  Signed: 'Đã ký',
  Failed: 'Ký thất bại',
};
