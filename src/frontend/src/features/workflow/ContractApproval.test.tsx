import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ContractApproval } from './ContractApproval';
import { WorkflowApiError, workflowGateway } from './workflowGateway';
import type { ContractItem } from '../contracts/contractGateway';

const contract: ContractItem = {
  id: 'contract-1',
  code: 'HD-2026-1',
  customerId: 'c',
  customerCode: 'KH-1',
  customerName: 'ABC',
  startDate: '2026-01-01',
  endDate: '2026-12-31',
  value: 1000,
  currencyCode: 'VND',
  paymentTerms: '30 ngày',
  serviceTerms: 'Kho bãi',
  paymentPeriods: 1,
  status: 'Draft',
  onHold: false,
  ownerAccountId: 'owner',
  ownerUserName: 'owner',
  createdAtUtc: '',
  updatedAtUtc: '',
  version: 5,
};

describe('ContractApproval', () => {
  it('retains the submission key after a lost response and refreshes after success', async () => {
    const user = userEvent.setup();
    const refreshed = vi.fn().mockResolvedValue(undefined);
    const gateway = {
      ...workflowGateway,
      history: vi.fn().mockResolvedValue([]),
      submit: vi
        .fn()
        .mockRejectedValueOnce(new WorkflowApiError('Mất kết nối', 'NETWORK_ERROR', 0))
        .mockResolvedValueOnce({ id: 'instance-1' }),
    };
    render(
      <ContractApproval
        contract={contract}
        accountId="owner"
        permissions={['CONTRACT_VIEW', 'CONTRACT_SUBMIT']}
        gateway={gateway}
        onRefresh={refreshed}
      />
    );
    const button = await screen.findByRole('button', { name: 'Trình duyệt' });
    await user.click(button);
    expect(await screen.findByText('Mất kết nối')).toBeInTheDocument();
    await user.click(button);
    await waitFor(() => expect(refreshed).toHaveBeenCalled());
    expect(gateway.submit.mock.calls[0][2]).toBe(gateway.submit.mock.calls[1][2]);
  });

  it('keeps the submit action unavailable to a reviewer who does not own the draft', async () => {
    render(
      <ContractApproval
        contract={contract}
        accountId="reviewer"
        permissions={['CONTRACT_VIEW', 'CONTRACT_SUBMIT']}
        gateway={{ ...workflowGateway, history: vi.fn().mockResolvedValue([]) }}
        onRefresh={async () => {}}
      />
    );
    await screen.findByText('Hồ sơ chưa có lượt duyệt.');
    expect(screen.queryByRole('button', { name: 'Trình duyệt' })).not.toBeInTheDocument();
  });
});
