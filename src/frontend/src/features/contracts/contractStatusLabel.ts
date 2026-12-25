import type { ContractStatus } from './contractGateway';

const labels: Record<ContractStatus, string> = {
  Draft: 'Bản nháp',
  RevisionRequested: 'Yêu cầu chỉnh sửa',
  Submitted: 'Đang duyệt',
  Approved: 'Đã duyệt',
  Active: 'Đang hiệu lực',
  Rejected: 'Đã từ chối',
  Cancelled: 'Đã hủy',
  Expired: 'Hết hiệu lực',
};

export function contractStatusLabel(status: ContractStatus): string {
  return labels[status] ?? 'Chưa xác định';
}
