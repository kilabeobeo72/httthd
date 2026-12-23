import { afterEach, describe, expect, it, vi } from 'vitest';
import { workflowGateway, WorkflowApiError } from './workflowGateway';

describe('workflowGateway', () => {
  afterEach(() => vi.restoreAllMocks());

  it('keeps the supplied command key across a network retry and sends document version', async () => {
    const fetcher = vi
      .spyOn(globalThis, 'fetch')
      .mockRejectedValueOnce(new TypeError('offline'))
      .mockResolvedValueOnce(new Response(JSON.stringify({ id: 'instance-1' }), { status: 200 }));
    const key = '2d024890-7fc1-4f0c-ad8a-df1a20183a7d';
    await expect(workflowGateway.submit('contract-1', 5, key)).rejects.toBeInstanceOf(
      WorkflowApiError
    );
    await workflowGateway.submit('contract-1', 5, key);
    for (const [, options] of fetcher.mock.calls) {
      expect(new Headers(options?.headers).get('Idempotency-Key')).toBe(key);
      expect(JSON.parse(String(options?.body))).toEqual({ documentVersion: 5 });
      expect(options?.credentials).toBe('include');
    }
  });

  it('reports a version conflict and expires a locked session', async () => {
    vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ code: 'CONCURRENT_UPDATE' }), { status: 409 })
      )
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ code: 'ACCOUNT_LOCKED' }), { status: 423 })
      );
    await expect(workflowGateway.history('id')).rejects.toMatchObject({
      code: 'CONCURRENT_UPDATE',
      status: 409,
    });
    const expired = vi.fn();
    window.addEventListener('auth:expired', expired);
    await expect(workflowGateway.history('id')).rejects.toMatchObject({ status: 423 });
    expect(expired).toHaveBeenCalledOnce();
    window.removeEventListener('auth:expired', expired);
  });
});
