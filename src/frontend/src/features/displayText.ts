export function internalCode(prefix: 'R' | 'T') {
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  return prefix + Array.from(bytes, byte => byte.toString(16).padStart(2, '0')).join('').toUpperCase();
}

export function personName(name: string) {
  return name.replace(/^(Kinh doanh|Khai thác|Kế toán|Pháp chế|Ban Giám đốc|Tài khoản khóa) Demo$/, '$1');
}

const stepNames = new Map([
  ['sales', 'Kinh doanh'],
  ['legal', 'Pháp chế'],
  ['bod', 'Ban Giám đốc'],
  ['accounting', 'Kế toán'],
  ['operations', 'Khai thác'],
  ['E2E Contract', 'Duyệt hợp đồng'],
  ['E2E PriceList', 'Duyệt bảng giá'],
  ['E2E Volume', 'Duyệt sản lượng'],
  ['E2E ContractAddendum', 'Duyệt phụ lục hợp đồng'],
  ['E2E ContractCancellation', 'Duyệt hủy hợp đồng'],
  ['E2E PaymentStatement', 'Duyệt bảng thanh toán'],
  ['E2E PaymentCancellation', 'Duyệt hủy bảng thanh toán'],
  ['E2E Payment', 'Duyệt bảng thanh toán'],
]);

export function workflowName(name: string) {
  return stepNames.get(name) ?? name;
}
