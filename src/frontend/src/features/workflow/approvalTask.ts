const tasks = new Map([
  ['Contract', 'Duyệt hợp đồng'],
  ['ContractAddendum', 'Duyệt phụ lục hợp đồng'],
  ['ContractCancellation', 'Duyệt yêu cầu hủy hợp đồng'],
  ['PriceList', 'Duyệt bảng giá'],
  ['PaymentStatement', 'Duyệt bảng thanh toán'],
  ['PaymentAdjustment', 'Duyệt điều chỉnh thanh toán'],
  ['PaymentCancellation', 'Duyệt yêu cầu hủy bảng thanh toán'],
]);

export function approvalTask(documentType: string) {
  return tasks.get(documentType) ?? 'Duyệt hồ sơ';
}
