import { ApprovalProgress } from './ApprovalProgress';
import { render, within, screen, waitFor } from '@testing-library/react';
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
    await user.click(within(await screen.findByRole('dialog')).getByRole('button', { name: 'Trình duyệt' }));
    expect(await screen.findByText('Mất kết nối')).toBeInTheDocument();
    await user.click(button);
    await user.click(within(await screen.findByRole('dialog')).getByRole('button', { name: 'Trình duyệt' }));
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
    await waitFor(() => expect(screen.queryByRole('status')).toBeNull());
    expect(screen.queryByRole('button', { name: 'Trình duyệt' })).not.toBeInTheDocument();
  });
});

describe('Approval history', () => {
  const submission = (round: number) => ({
    id: String(round), documentType: 'Contract', round, status: 'Running', definitionName: 'Duyệt hợp đồng',
    submittedByName: 'Nguyễn An', submittedByRoleName: 'Phòng Kinh doanh', submittedAtUtc: '2026-12-25T04:00:00Z',
    steps: [
      { id: 'a' + round, name: 'Kinh doanh', assigneeName: 'Nguyễn An', status: 'Approved', assignments: [] },
      { id: 'b' + round, name: 'Pháp chế', assigneeId: 'legal', assigneeName: 'Trần Lan', status: 'Current', assignments: [] },
    ],
  });

  function show(count: number) {
    const history = vi.fn().mockResolvedValue(Array.from({ length: count }, (_, i) => submission(i + 1)));
    render(<ApprovalProgress contract={contract} permissions={[]} submitPermission="CONTRACT_SUBMIT"
      gateway={{ ...workflowGateway, history }} onRefresh={vi.fn()} />);
  }

  it('shows one label per reviewer step and hides numbering for a single submission', async () => {
    show(1);
    await screen.findByRole('button', { name: 'Lịch sử' });
    expect(screen.queryByRole('combobox')).not.toBeInTheDocument();
    expect(screen.queryByText(/Lượt 1|Lần trình 1/)).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Pháp chế' })).toHaveAttribute('aria-current', 'step');
    expect(screen.queryByText('Đang xử lý')).toBeNull();
    expect(screen.queryByText('Đã duyệt')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Kinh doanh' })).toHaveAttribute('data-completed', 'true');
    expect(screen.queryByRole('button', { name: 'Duyệt' })).not.toBeInTheDocument();
  });

  it('opens the assigned decision, keeps past steps read only and preserves the draft opinion', async () => {
    const user = userEvent.setup();
    const history = vi.fn().mockResolvedValue([submission(1)]);
    render(<ApprovalProgress contract={contract} accountId="legal" permissions={['APPROVAL_ACTION']}
      submitPermission="CONTRACT_SUBMIT" gateway={{ ...workflowGateway, history }} onRefresh={vi.fn()} />);
    expect(await screen.findByRole('button', { name: 'Cho ý kiến' })).toBeVisible();
    expect(screen.queryByRole('heading')).toBeNull();
    expect(screen.queryByRole('textbox')).toBeNull();
    await user.click(screen.getByRole('button', { name: 'Cho ý kiến' }));
    expect(screen.getByRole('dialog')).toBeVisible();
    await user.type(screen.getByRole('textbox'), 'Cần sửa thời hạn');
    await user.click(screen.getByRole('button', { name: 'Đóng' }));
    await user.click(screen.getByRole('button', { name: 'Kinh doanh' }));
    expect(screen.queryByRole('button', { name: 'Duyệt' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Cho ý kiến' })).toBeNull();
    await user.click(screen.getByRole('button', { name: 'Pháp chế' }));
    await user.click(screen.getByRole('button', { name: 'Cho ý kiến' }));
    expect(screen.getByRole('textbox')).toHaveValue('Cần sửa thời hạn');
    expect(screen.getByRole('button', { name: 'Duyệt' })).toBeVisible();
  });

  it('yêu cầu lý do khi trả hồ sơ và chỉ đóng sau khi quyết định thành công', async () => {
    const user = userEvent.setup();
    const history = vi.fn().mockResolvedValueOnce([submission(1)]).mockResolvedValue([]);
    const decide = vi.fn().mockResolvedValue({ status: 'RevisionRequested' });
    render(<ApprovalProgress contract={contract} accountId="legal" permissions={['APPROVAL_ACTION']}
      submitPermission="CONTRACT_SUBMIT" gateway={{ ...workflowGateway, history, decide }} onRefresh={vi.fn()} />);
    await user.click(await screen.findByRole('button', { name: 'Cho ý kiến' }));
    await user.click(screen.getByRole('button', { name: 'Từ chối' }));
    expect(screen.getByRole('alert')).toHaveTextContent('Cần nhập lý do');
    expect(decide).not.toHaveBeenCalled();
    await user.type(screen.getByRole('textbox'), 'Sửa thời hạn');
    await user.click(screen.getByRole('button', { name: 'Yêu cầu chỉnh sửa' }));
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
    expect(decide).toHaveBeenCalledWith('1', expect.objectContaining({
      action: 'RequestRevision', reason: 'Sửa thời hạn', stepId: 'b1',
    }), expect.any(String));
  });

  it('hiển thị các lần trình và quyết định trên một dòng thời gian', async () => {
    const user = userEvent.setup();
    const first = submission(1);
    const second = { ...submission(2), submittedAtUtc: '2026-12-25T05:00:00Z' };
    const history = vi.fn().mockResolvedValue([second, { ...first, steps: [{ ...first.steps[0],
      roleName: 'Phòng Kinh tế', decision: { actorName: 'Hà Lan', occurredAtUtc: '2026-12-25T04:30:00Z', action: 'RequestRevision', reason: 'Sửa giá' },
    }] }]);
    render(<ApprovalProgress contract={contract} permissions={[]} submitPermission="CONTRACT_SUBMIT"
      gateway={{ ...workflowGateway, history }} onRefresh={vi.fn()} />);
    const toggle = await screen.findByRole('button', { name: 'Lịch sử' });
    expect(screen.queryByText('Sửa giá')).toBeNull();
    await user.click(toggle);
    const events = screen.getByRole('list', { name: 'Lịch sử xử lý' }).querySelectorAll('li');
    expect(events).toHaveLength(3);
    expect(events[0]).toHaveTextContent('Trình duyệt');
    expect(events[0]).toHaveTextContent('Nguyễn An · Phòng Kinh doanh');
    expect(events[1]).toHaveTextContent('Hà Lan · Phòng Kinh tế');
    expect(events[1]).toHaveTextContent('Sửa giá');
    expect(events[2]).toHaveTextContent('Trình lại');
    expect(screen.queryByRole('combobox')).toBeNull();
    await user.click(toggle);
    expect(screen.queryByText('Sửa giá')).toBeNull();
  });
});
