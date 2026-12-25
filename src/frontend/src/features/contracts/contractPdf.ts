import type { CustomerItem } from '../customers/customerGateway';
import type { ContractItem } from './contractGateway';
import { partyFields } from './ContractPaper';

const date = (value: string) => value.split('-').reverse().join('/');
import { renderPaper } from '../papers/renderPaper';
import type { PaperRow } from '../papers/PaperButton';

export async function createContractPdf(c: ContractItem, client?: CustomerItem) {
  function party(prefix: string, heading: string) {
    const rows = Object.entries(partyFields).map(([key, label]): PaperRow => {
      const known = prefix === 'client' ? key === 'name' ? c.customerName : client?.[key as keyof CustomerItem] : null;
      return [label, known ? String(known) : prefix === 'provider' && key === 'name' ? 'Công ty ABC' : '', heading + ' – ' + label];
    });
    return { heading, rows };
  }
  return renderPaper({
    title: 'Hợp đồng dịch vụ', code: c.code,
    status: ['Approved', 'Active', 'Expired', 'Cancelled'].includes(c.status) ? 'Nội dung hợp đồng gốc' : 'Dự thảo',
    sections: [
      { rows: [['Nơi ký', '', 'Nơi ký'], ['Ngày ký', '', 'Ngày ký']] },
      party('provider', 'Bên cung cấp dịch vụ'),
      party('client', 'Bên sử dụng dịch vụ'),
      { newPage: true, heading: 'Điều 1. Thời hạn và giá trị hợp đồng', rows: [
        ['Thời hạn', date(c.startDate) + ' – ' + date(c.endDate)],
        ['Giá trị hợp đồng', new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 6 }).format(c.value) + ' ' + c.currencyCode],
        ['Số kỳ thanh toán', String(c.paymentPeriods)],
      ] },
      { heading: 'Điều 2. Dịch vụ', rows: [['Nội dung dịch vụ', c.serviceTerms]] },
      { heading: 'Điều 3. Thanh toán', rows: [['Điều khoản', c.paymentTerms]] },
    ],
    signatures: ['Bên cung cấp dịch vụ', 'Bên sử dụng dịch vụ'],
  }, true);
}
