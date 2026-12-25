import { afterEach, describe, expect, it, vi } from 'vitest';
import { ContractApiError } from './contractGateway';
import {
  httpContractGateway,
  MAX_PDF_BYTES,
  translateContractFieldError,
  validateContractForm,
  validatePdfFileClient,
} from './httpContractGateway';

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

describe('httpContractGateway & validation helpers', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('validates contract form dates, positive integer value/periods, and required terms', () => {
    const errors = validateContractForm(
      {
        customerId: '',
        startDate: '2026-12-31',
        endDate: '2026-01-01',
        value: '100.5',
        currencyCode: '',
        paymentPeriods: '0',
        paymentTerms: '   ',
        serviceTerms: '',
      },
      true,
    );

    expect(errors.customerId).toMatch(/Thiếu khách hàng/i);
    expect(errors.endDate).toMatch(/không được trước ngày bắt đầu/i);
    expect(errors.value).toMatch(/số nguyên/i);
    expect(errors.currencyCode).toMatch(/Thiếu đồng tiền/i);
    expect(errors.paymentPeriods).toMatch(/lớn hơn 0/i);
    expect(errors.paymentTerms).toBeTruthy();
    expect(errors.serviceTerms).toBeTruthy();

    const valid = validateContractForm(
      {
        customerId: 'c1',
        startDate: '2026-01-01',
        endDate: '2026-12-31',
        value: '1200000000',
        currencyCode: 'VND',
        paymentPeriods: '12',
        paymentTerms: 'Thanh toán trong 15 ngày',
        serviceTerms: 'Vận chuyển theo SLA',
      },
      true,
    );
    expect(valid).toEqual({});
  });

  it('validates PDF files on client side (empty, oversized, non-PDF)', () => {
    const empty = new File([], 'empty.pdf', { type: 'application/pdf' });
    expect(validatePdfFileClient(empty)).toMatch(/0 byte/i);

    const oversized = new File([new Uint8Array(MAX_PDF_BYTES + 1)], 'big.pdf', {
      type: 'application/pdf',
    });
    expect(validatePdfFileClient(oversized)).toMatch(/10 MB/i);

    const wrongType = new File(['hello'], 'notes.txt', { type: 'text/plain' });
    expect(validatePdfFileClient(wrongType)).toMatch(/PDF/i);

    const validPdf = new File(['%PDF-1.4 sample'], 'contract.pdf', { type: 'application/pdf' });
    expect(validatePdfFileClient(validPdf)).toBeNull();
  });

  it('translates 409 CUSTOMER_SUSPENDED, CONTRACT_NOT_EDITABLE, CONCURRENT_UPDATE, ATTACHMENT_LIMIT', async () => {
    vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(jsonResponse({ code: 'CUSTOMER_SUSPENDED' }, 409))
      .mockResolvedValueOnce(jsonResponse({ code: 'CONTRACT_NOT_EDITABLE' }, 409))
      .mockResolvedValueOnce(jsonResponse({ code: 'CONCURRENT_UPDATE' }, 409))
      .mockResolvedValueOnce(jsonResponse({ code: 'ATTACHMENT_LIMIT' }, 409));

    const payload = {
      version: 1,
      startDate: '2026-01-01',
      endDate: '2026-12-31',
      value: 1000,
      currencyCode: 'VND',
      paymentTerms: 'A',
      serviceTerms: 'B',
      paymentPeriods: 1,
    };

    await expect(httpContractGateway.update('h1', payload)).rejects.toMatchObject({
      code: 'CUSTOMER_SUSPENDED',
      status: 409,
    });
    await expect(httpContractGateway.update('h1', payload)).rejects.toMatchObject({
      code: 'CONTRACT_NOT_EDITABLE',
      status: 409,
    });
    await expect(httpContractGateway.update('h1', payload)).rejects.toMatchObject({
      code: 'CONCURRENT_UPDATE',
      status: 409,
    });

    const pdf = new File(['%PDF-1.4'], 'test.pdf', { type: 'application/pdf' });
    await expect(httpContractGateway.uploadAttachment('h1', pdf)).rejects.toMatchObject({
      code: 'ATTACHMENT_LIMIT',
      status: 409,
    });
  });

  it('parses 400 INVALID_FILE and field errors accurately', async () => {
    vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(
        jsonResponse({ code: 'INVALID_FILE', fields: { file: 'NOT_PDF' } }, 400),
      )
      .mockResolvedValueOnce(
        jsonResponse({ code: 'INVALID_INPUT', fields: { customerId: 'IMMUTABLE' } }, 400),
      );

    const fakePdf = new File(['not-pdf'], 'fake.pdf', { type: 'application/pdf' });
    await expect(httpContractGateway.uploadAttachment('h1', fakePdf)).rejects.toSatisfy(
      (err: unknown) => {
        expect(err).toBeInstanceOf(ContractApiError);
        expect((err as ContractApiError).code).toBe('INVALID_FILE');
        expect((err as ContractApiError).message).toMatch(/%PDF-/);
        return true;
      },
    );

    expect(translateContractFieldError('customerId', 'IMMUTABLE')).toMatch(/Không thể thay đổi khách hàng/i);
    await expect(
      httpContractGateway.update('h1', {
        version: 1,
        customerId: 'c2',
        startDate: '2026-01-01',
        endDate: '2026-12-31',
        value: 1000,
        currencyCode: 'VND',
        paymentTerms: 'A',
        serviceTerms: 'B',
        paymentPeriods: 1,
      }),
    ).rejects.toMatchObject({ code: 'INVALID_INPUT', status: 400 });
  });

  it('sends multipart FormData on upload and replace, and builds secure download URL', async () => {
    const fetchMock = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(
        jsonResponse(
          {
            id: 'f1',
            fileName: 'hd.pdf',
            contentType: 'application/pdf',
            sizeBytes: 120,
            uploadedAtUtc: '2026-12-01T00:00:00Z',
            uploadedByAccountId: 'u1',
            uploadedByUserName: 'demo.sales',
          },
          201,
        ),
      )
      .mockResolvedValueOnce(new Response(null, { status: 204 }));

    const pdf = new File(['%PDF-1.4'], 'hd.pdf', { type: 'application/pdf' });
    const uploaded = await httpContractGateway.uploadAttachment('c1', pdf);
    expect(uploaded.fileName).toBe('hd.pdf');
    expect(fetchMock.mock.calls[0]?.[0]).toBe('/api/contracts/c1/attachments');
    expect(fetchMock.mock.calls[0]?.[1]?.body).toBeInstanceOf(FormData);

    await httpContractGateway.deleteAttachment('c1', 'f1');
    expect(fetchMock.mock.calls[1]?.[0]).toBe('/api/contracts/c1/attachments/f1');
    expect(httpContractGateway.downloadAttachmentUrl('c1', 'f1')).toBe(
      '/api/contracts/c1/attachments/f1',
    );
  });

  it('dispatches auth:expired on 401 and 423', async () => {
    const listener = vi.fn();
    window.addEventListener('auth:expired', listener);
    vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(jsonResponse({ code: 'SESSION_INVALID' }, 401))
      .mockResolvedValueOnce(jsonResponse({ code: 'ACCOUNT_LOCKED' }, 423));

    await expect(httpContractGateway.list()).rejects.toMatchObject({ status: 401 });
    await expect(httpContractGateway.list()).rejects.toMatchObject({ status: 423 });
    expect(listener).toHaveBeenCalledTimes(2);
    window.removeEventListener('auth:expired', listener);
  });
});
