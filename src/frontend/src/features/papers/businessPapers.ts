import type { Paper, PaperRow } from './PaperButton';
import type { CustomerItem } from '../customers/customerGateway';
import { contractChangeTitle, type ContractChangeItem } from '../contracts/contractChangeGateway';
import { contractStatusLabel } from '../contracts/contractStatusLabel';
import type { PriceList, Volume } from '../pricing/pricingGateway';
import { formatDecimal as decimal, paymentStatus, type Cancellation, type Payment } from '../payments/paymentGateway';

const date = (v: string) => v.split('-').reverse().join('/');
const period = (start: string, end: string) => date(start) + ' – ' + date(end);
const signature: PaperRow = ['Ngày ký', '', 'Ngày ký'];
const company: PaperRow = ['Bên cung cấp dịch vụ', '', 'Bên cung cấp dịch vụ'];
const customer: PaperRow = ['Tên khách hàng', '', 'Tên khách hàng'];
const parties: Paper['signatures'] = ['Bên cung cấp dịch vụ', 'Đại diện khách hàng'];

export function customerPaper(c: CustomerItem): Paper {
  return {
    title: 'Phiếu thông tin khách hàng', code: c.code,
    status: c.status === 'Active' ? 'Đang hoạt động' : 'Tạm ngưng',
    sections: [
      { heading: 'Thông tin doanh nghiệp', rows: [
        ['Tên khách hàng', c.name], ['Mã số thuế', c.taxCode], ['Địa chỉ', c.address, 'Địa chỉ'],
      ] },
      { heading: 'Liên hệ', rows: [
        ['Người đại diện', c.representative, 'Người đại diện'], ['Chức vụ', '', 'Chức vụ'],
        ['Điện thoại', c.contactPhone, 'Điện thoại'], ['Thư điện tử', c.contactEmail, 'Thư điện tử'], signature,
      ] },
    ], signatures: ['Người lập phiếu', 'Đại diện khách hàng'],
  };
}

export function changePaper(c: ContractChangeItem): Paper {
  const addendum = c.documentType === 'ContractAddendum';
  const rows: PaperRow[] = [['Ngày dự kiến áp dụng', date(c.requestedDate)]];
  if (c.effectiveDate) rows.push(['Ngày áp dụng đã duyệt', date(c.effectiveDate)]);
  if (c.endDate) rows.push(['Ngày kết thúc mới', date(c.endDate)]);
  if (c.paymentTerms) rows.push(['Thanh toán mới', c.paymentTerms]);
  if (c.reason) rows.push(['Lý do', c.reason]);
  return {
    title: contractChangeTitle(c.documentType), status: contractStatusLabel(c.status), code: c.code,
    sections: [
      { rows: [company, customer, signature] },
      { heading: 'Hợp đồng gốc', rows: [
        ['Số hợp đồng', c.contractCode], ['Thời hạn', period(c.contractStartDate, c.contractEndDate)],
        ['Dịch vụ', c.contractServiceTerms], ['Thanh toán', c.contractPaymentTerms],
      ] },
      { heading: addendum ? 'Nội dung điều chỉnh' : 'Đề nghị hủy', rows },
    ],
    table: c.services.length ? {
      labels: ['Thay đổi', 'Dịch vụ', 'Đơn vị', 'Đơn giá ' + c.currencyCode], widths: [82, 210, 82, 129],
      rows: c.services.map(s => [s.addsService ? 'Bổ sung' : 'Đổi giá', s.serviceName || s.serviceCode, s.unit,
        s.unitPrice === null ? '—' : s.unitPrice.toLocaleString('vi-VN', { maximumFractionDigits: 6 })]),
    } : undefined,
    signatures: addendum ? parties : ['Người đề nghị', 'Người phê duyệt'],
  };
}

export function servicePaper(s: PriceList | Volume, status: string): Paper {
  const price = 'unitPrice' in s;
  const scope = s.contractId ? 'Số hợp đồng' : 'Mã khách hàng';
  const rows: PaperRow[] = price ? [
    ['Phiên bản', String(s.revision)], ['Thời hạn áp dụng', period(s.effectiveFrom, s.effectiveTo)],
    ['Đơn giá', decimal(s.unitPrice) + ' / ' + s.unit], ['Loại tiền', '', 'Loại tiền'],
    ['Thuế giá trị gia tăng', decimal(s.taxRate) + ' %'],
  ] : [
    ['Kỳ ghi nhận', period(s.periodStart, s.periodEnd)], ['Sản lượng', decimal(s.quantity) + ' ' + s.unit],
    ['Chứng từ nguồn', s.sourceDocument, 'Chứng từ nguồn'],
  ];
  if (!price && s.confirmedAtUtc) rows.push(['Ngày xác nhận', new Date(s.confirmedAtUtc).toLocaleDateString('vi-VN')]);
  if (!price && s.lockedAtUtc) rows.push(['Ngày khóa kỳ', new Date(s.lockedAtUtc).toLocaleDateString('vi-VN')]);
  return {
    title: price ? 'Bảng giá dịch vụ' : 'Phiếu ghi nhận sản lượng', code: s.code, status,
    sections: [
      { rows: [company, customer, [scope, s.scopeCode, scope], signature] },
      { heading: 'Chi tiết dịch vụ', rows: [['Dịch vụ', s.serviceName], ...rows] },
    ],
    signatures: price ? ['Người lập bảng giá', 'Người phê duyệt'] : ['Người ghi nhận', 'Người xác nhận'],
  };
}

export function paymentPaper(p: Payment, cancellation?: Cancellation): Paper {
  const adjustment = p.kind === 'Adjustment';
  const rows: PaperRow[] = [company, ['Khách hàng', p.customerName], ['Số hợp đồng', p.contractCode],
    ['Kỳ thanh toán', period(p.periodStart, p.periodEnd)], ['Loại tiền', p.currencyCode], signature];
  if (cancellation) rows.push(['Bảng đề nghị hủy', p.code], ['Lý do hủy', cancellation.reason]);
  else {
    if (adjustment) rows.push(['Số bảng gốc', '', 'Số bảng gốc']);
    if (p.reason) rows.push(['Lý do lập hồ sơ', p.reason]);
  }
  return {
    title: cancellation ? 'Yêu cầu hủy bảng thanh toán' : adjustment ? 'Bảng điều chỉnh thanh toán' : 'Bảng thanh toán',
    code: cancellation?.code ?? p.code, status: paymentStatus[cancellation?.status ?? p.status],
    sections: [{ rows }],
    table: {
      labels: ['Dịch vụ', 'Sản lượng', 'Đơn giá', 'Thuế %', 'Trước thuế', 'Tiền thuế', 'Tổng cộng'],
      widths: [113, 67, 67, 42, 72, 66, 76],
      rows: p.lines.map(l => [
        l.serviceName + (l.isIncluded ? '' : ' (đã loại)'), decimal(l.quantity) + ' ' + l.unit,
        decimal(l.unitPrice), decimal(l.taxRate), ...[l.net, l.tax, l.total].map(v => l.isIncluded ? decimal(v, 2) : '—'),
      ]),
    },
    totals: [['Cộng trước thuế', decimal(p.net, 2)], ['Thuế giá trị gia tăng', decimal(p.tax, 2)],
      ['Tổng thanh toán', decimal(p.total, 2) + ' ' + p.currencyCode]],
    signatures: cancellation ? ['Người đề nghị', 'Người phê duyệt'] : parties,
  };
}
