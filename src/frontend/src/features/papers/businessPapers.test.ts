import { expect, it } from 'vitest';
import type { Payment } from '../payments/paymentGateway';
import type { Volume } from '../pricing/pricingGateway';
import { paymentPaper, servicePaper } from './businessPapers';

it('giữ nguyên số tiền lớn, đánh dấu dòng đã loại và tách yêu cầu hủy khỏi bảng gốc', () => {
  const p = {
    code: 'TT-01', kind: 'Adjustment', periodStart: '2027-01-01', periodEnd: '2027-01-31',
    currencyCode: 'VND', total: '9007199254740993.51', net: '0', tax: '0',
    lines: [{ serviceName: 'Bốc xếp', isIncluded: false, quantity: '1', unit: 'tấn', unitPrice: '500', taxRate: '5' }],
  } as Payment;
  const adjustment = paymentPaper(p);
  expect(adjustment.title).toBe('Bảng điều chỉnh thanh toán');
  expect(adjustment.totals?.at(-1)?.[1]).toBe('9.007.199.254.740.993,51 VND');
  expect(adjustment.table?.rows[0].slice(-3)).toEqual(['—', '—', '—']);
  const cancellation = paymentPaper(p, { code: 'H-01', reason: 'Trùng kỳ', status: 'Draft',
    id: 'internal', ownerAccountId: 'internal', originalPaymentId: 'internal', version: 1 });
  expect(cancellation.code).toBe('H-01');
  expect(cancellation.sections[0].rows).toContainEqual(['Bảng đề nghị hủy', 'TT-01']);
  expect(JSON.stringify(cancellation)).not.toContain('internal');
});

it('phiếu sản lượng giữ chứng từ nguồn và không in định danh nội bộ', () => {
  const item = { contractId: 'internal', scopeCode: 'HD-01', quantity: '10.25', unit: 'tấn',
    serviceName: 'Lưu kho', sourceDocument: 'Biên bản giao hàng', periodStart: '2027-01-01',
    periodEnd: '2027-02-01', reservedPaymentId: 'internal' } as Volume;
  const paper = servicePaper(item, 'Đã xác nhận');
  expect(paper.sections[1].rows).toContainEqual(['Sản lượng', '10,25 tấn']);
  expect(JSON.stringify(paper)).toContain('Biên bản giao hàng');
  expect(JSON.stringify(paper)).not.toContain('internal');
});
