import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { DocumentSigningPanel } from './DocumentSigningPanel';
import { SigningManagement } from './SigningManagement';
import type {
  DocumentIssuance,
  EligibleSigningDocument,
  SigningGateway,
  SigningSession,
} from './signingGateway';

function sampleSession(overrides: Partial<SigningSession> = {}): SigningSession {
  return {
    id: 'ss-1',
    code: 'KS-2026-000001',
    documentType: 'Contract',
    documentId: 'doc-1',
    documentCode: 'HD-2026-000001',
    documentVersion: 4,
    documentStatus: 'Approved',
    customerName: 'Công ty ABC',
    ownerAccountId: 'u-sales',
    requestedById: 'u-acc',
    requestedByName: 'Kế toán A',
    signerName: 'Giám đốc B',
    signerEmail: 'director@abc.vn',
    providerCode: 'MockESign',
    externalTransactionId: null,
    signingUrl: null,
    status: 'WaitingToSend',
    failureReason: null,
    cancelReason: null,
    payloadFileName: 'HD-2026-000001-KS-2026-000001.pdf',
    payloadSha256: 'a'.repeat(64),
    signedArtifactHash: null,
    attemptCount: 1,
    version: 1,
    createdAtUtc: '2026-12-28T08:00:00Z',
    updatedAtUtc: '2026-12-28T08:00:00Z',
    sentAtUtc: null,
    completedAtUtc: null,
    issuanceId: null,
    issuanceNumber: null,
    ...overrides,
  };
}

function sampleIssuance(overrides: Partial<DocumentIssuance> = {}): DocumentIssuance {
  return {
    id: 'iss-1',
    issuanceNumber: 'PH-2026-000001',
    documentType: 'Contract',
    documentId: 'doc-1',
    documentCode: 'HD-2026-000001',
    documentVersion: 4,
    customerName: 'Công ty ABC',
    ownerAccountId: 'u-sales',
    signingSessionId: 'ss-1',
    signingSessionCode: 'KS-2026-000001',
    providerCode: 'MockESign',
    signerName: 'Giám đốc B',
    signerEmail: 'director@abc.vn',
    issuedById: 'u-acc',
    issuedByName: 'Kế toán A',
    issuedAtUtc: '2026-12-28T08:15:00Z',
    artifactFileName: 'PH-2026-000001-HD-2026-000001.pdf',
    artifactContentType: 'application/pdf',
    artifactSizeBytes: 1200,
    artifactSha256: 'b'.repeat(64),
    notes: 'Phát hành bản chính thức',
    version: 1,
    ...overrides,
  };
}

describe('Package C - SigningManagement & DocumentSigningPanel', () => {
  it('completes F7 signing flow and F8 official issuance with idempotency key preserved on retry', async () => {
    const user = userEvent.setup();
    const eligibleDoc: EligibleSigningDocument = {
      documentType: 'Contract',
      documentId: 'doc-1',
      documentCode: 'HD-2026-000001',
      documentVersion: 4,
      documentStatus: 'Approved',
      summary: '5.000.000 VND',
      customerName: 'Công ty ABC',
      latestSigningStatus: 'NotRequested',
      latestSigningSessionId: null,
      issuanceNumber: null,
    };

    let currentSession: SigningSession | null = null;
    let currentIssuance: DocumentIssuance | null = null;
    const createKeys: string[] = [];

    const gateway: SigningGateway = {
      eligible: vi.fn(async () => [
        {
          ...eligibleDoc,
          latestSigningStatus: currentSession?.status ?? 'NotRequested',
          latestSigningSessionId: currentSession?.id ?? null,
          issuanceNumber: currentIssuance?.issuanceNumber ?? null,
        },
      ]),
      listSessions: vi.fn(async () => ({
        items: currentSession ? [currentSession] : [],
        page: 1,
        pageSize: 20,
        totalCount: currentSession ? 1 : 0,
      })),
      getSession: vi.fn(async () => currentSession!),
      createSession: vi.fn(async (input, key) => {
        createKeys.push(key);
        if (createKeys.length === 1) throw new Error('Network lost');
        currentSession = sampleSession({
          signerName: input.signerName,
          signerEmail: input.signerEmail,
        });
        return currentSession;
      }),
      dispatchSession: vi.fn(async () => {
        currentSession = sampleSession({
          status: 'Signing',
          version: 2,
          externalTransactionId: 'MOCK-KS-2026-000001-A1',
        });
        return currentSession;
      }),
      retrySession: vi.fn(),
      cancelSession: vi.fn(),
      simulateCallback: vi.fn(async () => {
        currentSession = sampleSession({
          status: 'Signed',
          version: 3,
          externalTransactionId: 'MOCK-KS-2026-000001-A1',
          completedAtUtc: '2026-12-28T08:10:00Z',
        });
        return currentSession;
      }),
      listIssuances: vi.fn(async () => ({
        items: currentIssuance ? [currentIssuance] : [],
        page: 1,
        pageSize: 20,
        totalCount: currentIssuance ? 1 : 0,
      })),
      getIssuance: vi.fn(async () => currentIssuance!),
      issueDocument: vi.fn(async (input) => {
        expect(input.signingSessionId).toBe('ss-1');
        currentIssuance = sampleIssuance({ notes: input.notes ?? null });
        currentSession = sampleSession({
          status: 'Signed',
          version: 3,
          issuanceId: currentIssuance.id,
          issuanceNumber: currentIssuance.issuanceNumber,
        });
        return currentIssuance;
      }),
      downloadIssuanceUrl: (id, preview) =>
        `/api/issuances/${id}/download${preview ? '?preview=true' : ''}`,
    };

    render(<SigningManagement permissions={['CONTRACT_VIEW', 'ESIGN_REQUEST']} gateway={gateway} />);

    expect(await screen.findByText('HD-2026-000001')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Gửi ký' }));
    await user.type(screen.getByLabelText('Tên người đại diện ký'), 'Giám đốc B');
    await user.type(screen.getByLabelText('Email nhận ký điện tử'), 'director@abc.vn');
    await user.click(screen.getByRole('button', { name: 'Xác nhận gửi ký' }));

    expect(await screen.findByRole('alert')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Xác nhận gửi ký' }));
    expect(createKeys).toHaveLength(2);
    expect(createKeys[0]).toBe(createKeys[1]);

    expect(await screen.findByText('Chi tiết phiên ký KS-2026-000001')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Đẩy sang dịch vụ ký' }));
    await waitFor(() => expect(screen.getAllByText('Đang ký').length).toBeGreaterThan(0));

    await user.click(screen.getByRole('button', { name: 'Xác nhận ký thành công' }));
    expect(await screen.findByRole('button', { name: 'Phát hành bản chính thức' })).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Phát hành bản chính thức' }));
    await user.type(screen.getByLabelText('Ghi chú phát hành (tùy chọn)'), 'Lưu kho chính thức');
    await user.click(screen.getByRole('button', { name: 'Xác nhận phát hành' }));

    expect(
      await screen.findByRole('heading', { name: 'Hồ sơ phát hành PH-2026-000001' })
    ).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Xem PDF' })).toHaveAttribute(
      'href',
      '/api/issuances/iss-1/download?preview=true'
    );
  });

  it('requires a reason when cancelling an active signing session', async () => {
    const user = userEvent.setup();
    let session = sampleSession({ status: 'Signing', version: 2 });
    const gateway: SigningGateway = {
      eligible: vi.fn(async () => []),
      listSessions: vi.fn(async () => ({ items: [session], page: 1, pageSize: 20, totalCount: 1 })),
      getSession: vi.fn(async () => session),
      createSession: vi.fn(),
      dispatchSession: vi.fn(),
      retrySession: vi.fn(),
      cancelSession: vi.fn(async (_id, input) => {
        session = sampleSession({ status: 'Cancelled', cancelReason: input.reason, version: 3 });
        return session;
      }),
      simulateCallback: vi.fn(),
      listIssuances: vi.fn(async () => ({ items: [], page: 1, pageSize: 20, totalCount: 0 })),
      getIssuance: vi.fn(),
      issueDocument: vi.fn(),
      downloadIssuanceUrl: (id) => `/api/issuances/${id}/download`,
    };

    render(
      <DocumentSigningPanel
        documentType="PaymentStatement"
        documentId="doc-1"
        documentCode="BTT-2026-000001"
        documentStatus="Approved"
        permissions={['PAYMENT_VIEW', 'ESIGN_REQUEST']}
        gateway={gateway}
      />
    );

    await user.click(await screen.findByRole('button', { name: 'Hủy phiên ký' }));
    const confirmBtn = screen.getByRole('button', { name: 'Xác nhận hủy' });
    expect(confirmBtn).toBeDisabled();

    await user.type(screen.getByLabelText('Lý do hủy phiên ký'), 'Hủy do cập nhật bảng thanh toán');
    expect(confirmBtn).toBeEnabled();
    await user.click(confirmBtn);

    expect(await screen.findByText(/Lý do hủy phiên ký: Hủy do cập nhật bảng thanh toán/)).toBeInTheDocument();
    expect(gateway.cancelSession).toHaveBeenCalledTimes(1);
  });

  it('supports retrying failed signing and hides mutation controls without ESIGN_REQUEST', async () => {
    const user = userEvent.setup();
    let session = sampleSession({
      status: 'Failed',
      version: 2,
      failureReason: 'Email người ký không hợp lệ',
    });

    const gateway: SigningGateway = {
      eligible: vi.fn(async () => []),
      listSessions: vi.fn(async () => ({ items: [session], page: 1, pageSize: 20, totalCount: 1 })),
      getSession: vi.fn(async () => session),
      createSession: vi.fn(),
      dispatchSession: vi.fn(),
      retrySession: vi.fn(async (_id, input) => {
        session = sampleSession({
          status: 'WaitingToSend',
          attemptCount: 2,
          version: 3,
          signerName: input.signerName ?? session.signerName,
          signerEmail: input.signerEmail ?? session.signerEmail,
          failureReason: null,
        });
        return session;
      }),
      cancelSession: vi.fn(),
      simulateCallback: vi.fn(),
      listIssuances: vi.fn(async () => ({ items: [], page: 1, pageSize: 20, totalCount: 0 })),
      getIssuance: vi.fn(),
      issueDocument: vi.fn(),
      downloadIssuanceUrl: (id) => `/api/issuances/${id}/download`,
    };

    const { rerender } = render(
      <DocumentSigningPanel
        documentType="Contract"
        documentId="doc-1"
        documentCode="HD-2026-000001"
        documentStatus="Approved"
        permissions={['CONTRACT_VIEW']}
        gateway={gateway}
      />
    );

    expect(await screen.findByText(/Lý do ký thất bại: Email người ký không hợp lệ/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Gửi lại phiên ký' })).not.toBeInTheDocument();

    rerender(
      <DocumentSigningPanel
        documentType="Contract"
        documentId="doc-1"
        documentCode="HD-2026-000001"
        documentStatus="Approved"
        permissions={['CONTRACT_VIEW', 'ESIGN_REQUEST']}
        gateway={gateway}
      />
    );

    await user.click(screen.getByRole('button', { name: 'Gửi lại phiên ký' }));
    const emailInput = screen.getByLabelText('Email nhận ký');
    await user.clear(emailInput);
    await user.type(emailInput, 'new-director@abc.vn');
    await user.click(screen.getByRole('button', { name: 'Gửi lại' }));

    expect(await screen.findByText('Lần 2')).toBeInTheDocument();
    expect(gateway.retrySession).toHaveBeenCalledTimes(1);
  });
});
