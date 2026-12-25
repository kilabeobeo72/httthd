import { afterEach, describe, expect, it, vi } from 'vitest';
import { CustomerApiError } from './customerGateway';
import {
  httpCustomerGateway,
  normalizeTaxCode,
  translateCustomerFieldError,
  validateCustomerForm,
} from './httpCustomerGateway';

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

describe('httpCustomerGateway & validation helpers', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('normalizes tax code by removing spaces while preserving leading zeros', () => {
    expect(normalizeTaxCode(' 00 123 456 78 ')).toBe('0012345678');
    expect(normalizeTaxCode('0102-345678')).toBe('0102-345678');
  });

  it('validates customer form required fields and email format', () => {
    const emptyErrors = validateCustomerForm({
      name: '   ',
      taxCode: '   ',
      address: '',
      representative: '',
      contactEmail: 'invalid-email',
      contactPhone: '',
    });
    expect(emptyErrors.name).toBe('Tên khách hàng không được để trống.');
    expect(emptyErrors.taxCode).toBe('Mã số thuế không được để trống.');
    expect(emptyErrors.contactEmail).toBe('Thư điện tử không đúng định dạng hợp lệ.');

    const validErrors = validateCustomerForm({
      name: 'Công ty TNHH An Phát',
      taxCode: '0012345678',
      address: 'Hà Nội',
      representative: 'Trần Hoàng Nam',
      contactEmail: 'nam@anphat.vn',
      contactPhone: '0912345678',
    });
    expect(validErrors).toEqual({});
  });

  it('sends query parameters when listing customers', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse({ items: [], page: 2, pageSize: 10, totalCount: 0 }),
    );

    const page = await httpCustomerGateway.list({
      page: 2,
      pageSize: 10,
      search: ' 0102 ',
      status: 'suspended',
    });

    expect(page.totalCount).toBe(0);
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/customers?page=2&pageSize=10&search=0102&status=suspended',
      expect.objectContaining({ method: 'GET', credentials: 'include' }),
    );
  });

  it('maps 409 DUPLICATE_FIELD for taxCode and translates field message', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse(
        { code: 'DUPLICATE_FIELD', message: 'DUPLICATE_FIELD', fields: { taxCode: 'DUPLICATE' } },
        409,
      ),
    );

    await expect(
      httpCustomerGateway.create({
        name: 'Công ty A',
        taxCode: '0102345678',
        address: '',
        representative: '',
        contactEmail: '',
        contactPhone: '',
      }),
    ).rejects.toSatisfy((err: unknown) => {
      expect(err).toBeInstanceOf(CustomerApiError);
      const apiErr = err as CustomerApiError;
      expect(apiErr.status).toBe(409);
      expect(apiErr.code).toBe('DUPLICATE_FIELD');
      expect(apiErr.fields?.taxCode).toBe('DUPLICATE');
      expect(translateCustomerFieldError('taxCode', 'DUPLICATE')).toBe('Mã số thuế đã tồn tại');
      return true;
    });
  });

  it('maps 409 CONCURRENT_UPDATE on PUT with version', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse({ code: 'CONCURRENT_UPDATE', message: 'CONCURRENT_UPDATE' }, 409),
    );

    await expect(
      httpCustomerGateway.update('c1', {
        version: 3,
        name: 'Công ty A',
        taxCode: '0102345678',
        address: '',
        representative: '',
        contactEmail: '',
        contactPhone: '',
      }),
    ).rejects.toMatchObject({ code: 'CONCURRENT_UPDATE', status: 409 });

    expect(fetchMock).toHaveBeenCalledWith(
      '/api/customers/c1',
      expect.objectContaining({
        method: 'PUT',
        body: expect.stringContaining('"version":3'),
      }),
    );
  });

  it('maps 409 STATE_CONFLICT on suspend/reactivate and 404 CUSTOMER_NOT_FOUND', async () => {
    vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(jsonResponse({ code: 'STATE_CONFLICT' }, 409))
      .mockResolvedValueOnce(jsonResponse({ code: 'CUSTOMER_NOT_FOUND' }, 404));

    await expect(httpCustomerGateway.reactivate('c1', 'Đã thanh toán')).rejects.toMatchObject({
      code: 'STATE_CONFLICT',
      status: 409,
    });
    await expect(httpCustomerGateway.get('missing')).rejects.toMatchObject({
      code: 'CUSTOMER_NOT_FOUND',
      status: 404,
    });
  });

  it('dispatches auth:expired event on 401 and 423 responses', async () => {
    const listener = vi.fn();
    window.addEventListener('auth:expired', listener);
    vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(jsonResponse({ code: 'SESSION_INVALID' }, 401))
      .mockResolvedValueOnce(jsonResponse({ code: 'ACCOUNT_LOCKED' }, 423));

    await expect(httpCustomerGateway.list()).rejects.toMatchObject({ status: 401 });
    await expect(httpCustomerGateway.list()).rejects.toMatchObject({ status: 423 });
    expect(listener).toHaveBeenCalledTimes(2);
    window.removeEventListener('auth:expired', listener);
  });

  it('handles network errors with a Vietnamese connectivity message', async () => {
    vi.spyOn(globalThis, 'fetch').mockRejectedValue(new TypeError('Failed to fetch'));

    await expect(httpCustomerGateway.list()).rejects.toThrow(/Không thể kết nối máy chủ/);
  });
});
