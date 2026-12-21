import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { WorkflowManagement } from './WorkflowManagement';
import { workflowGateway, type Approval } from './workflowGateway';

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
