import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { WorkflowManagement } from './WorkflowManagement';
import { workflowGateway, type Approval } from './workflowGateway';
import { paymentGateway } from '../payments/paymentGateway';
import { contractChangeGateway } from '../contracts/contractChangeGateway';

function item(code: string): Approval {
  return {
    id: code,
    documentId: code,
    documentType: 'Contract',
    documentCode: code,
    ownerAccountId: 'owner',
    submittedBy: 'owner',
    submittedByName: 'Người lập',
    round: 1,
    definitionId: 'definition',
    definitionRevision: 1,
    definitionName: 'Duyệt',
    documentVersion: 2,
    status: 'Running',
    version: 1,
    submittedAtUtc: '2026-12-21T01:00:00Z',
    completedAtUtc: null,
    documentSnapshot: {
      code,
      customer: { name: 'ABC' },
      startDate: '',
      endDate: '',
      value: 100,
      currencyCode: 'VND',
      paymentTerms: '',
      serviceTerms: '',
      paymentPeriods: 1,
      attachments: [],
    },
    steps: [],
  };
}

describe('WorkflowManagement inbox', () => {
  afterEach(() => vi.restoreAllMocks());
  it('opens a payment from the approval inbox through the payment reader', async () => {
    const payment = {
      ...item('BTT-2026-000001'),
      documentType: 'PaymentStatement',
      documentId: 'payment-id',
    };
    vi.spyOn(workflowGateway, 'inbox').mockResolvedValue({
      page: 1,
      pageSize: 20,
      totalCount: 1,
      items: [payment],
    });
    const get = vi
      .spyOn(paymentGateway, 'get')
      .mockRejectedValue(new Error('Nguồn hồ sơ thanh toán'));
    const user = userEvent.setup();
    render(
      <WorkflowManagement
        mode="approvals"
        accountId="reviewer"
        permissions={['PAYMENT_VIEW', 'APPROVAL_ACTION']}
        visibleNavItems={['approvals']}
        onNavigateTab={() => {}}
      />
    );
    await user.click(await screen.findByRole('button', { name: 'Mở BTT-2026-000001' }));
    expect(await screen.findByText('Nguồn hồ sơ thanh toán')).toBeInTheDocument();
    expect(get).toHaveBeenCalledWith('payment-id');
  });
  it.each(['ContractAddendum', 'ContractCancellation'] as const)(
    'opens %s through its own reader',
    async (documentType) => {
      vi.spyOn(workflowGateway, 'inbox').mockResolvedValue({
        page: 1, pageSize: 20, totalCount: 1,
        items: [{ ...item('HS-001'), documentType, documentId: 'change-id' }],
      });
      const get = vi.spyOn(contractChangeGateway, 'get').mockRejectedValue(new Error('Nguồn hồ sơ hợp đồng'));
      const payment = vi.spyOn(paymentGateway, 'get');
      const user = userEvent.setup();
      render(<WorkflowManagement mode="approvals" accountId="reviewer"
        permissions={['CONTRACT_VIEW', 'APPROVAL_ACTION']} visibleNavItems={['approvals']} onNavigateTab={() => {}} />);
      await user.click(await screen.findByRole('button', { name: 'Mở HS-001' }));
      expect(await screen.findByText('Nguồn hồ sơ hợp đồng')).toBeInTheDocument();
      expect(get).toHaveBeenCalledWith(documentType, 'change-id');
      expect(payment).not.toHaveBeenCalled();
    }
  );
  it('returns to an available page when approvals on the last page disappear', async () => {
    let reduced = false;
    vi.spyOn(workflowGateway, 'inbox').mockImplementation(async (page = 1) => ({
      page,
      pageSize: 20,
      totalCount: reduced ? 20 : 21,
      items: page === 1 ? [item('HD-remaining')] : reduced ? [] : [item('HD-last')],
    }));
    const user = userEvent.setup();
    render(
      <WorkflowManagement
        mode="approvals"
        permissions={['APPROVAL_ACTION', 'CONTRACT_VIEW']}
        visibleNavItems={['approvals']}
        onNavigateTab={() => {}}
      />
    );
    await screen.findByRole('button', { name: 'Mở HD-remaining' });
    await user.click(screen.getByRole('button', { name: 'Trang sau' }));
    await screen.findByRole('button', { name: 'Mở HD-last' });
    reduced = true;
    await user.click(screen.getByRole('button', { name: 'Tải lại' }));
    expect(await screen.findByRole('button', { name: 'Mở HD-remaining' })).toBeInTheDocument();
  });
});
