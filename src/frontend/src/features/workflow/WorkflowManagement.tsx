import { useEffect, useState } from 'react';
import { AppSidebar } from '../../shared/ui/AppSidebar';
import { Icon } from '../../shared/ui/Icon';
import type { SessionControls } from '../users/UserManagement';
import { ContractDetailView } from '../contracts/ContractDetailView';
import { ContractChangeDetail } from '../contracts/ContractChangeDetail';
import type { ContractItem } from '../contracts/contractGateway';
import { httpContractGateway } from '../contracts/httpContractGateway';
import { WorkflowConfig } from './WorkflowConfig';
import { workflowGateway, type ApprovalPage } from './workflowGateway';
import './workflow.css';
import { PaymentManagement } from '../payments/PaymentManagement';
import { PaymentDetail, CancellationDetail } from '../payments/PaymentDetail';
import { BusinessAssistant } from '../business-assistant/BusinessAssistant';
import { BPackageManagement, PriceListReview } from '../pricing/BPackageManagement';

export function WorkflowManagement({
  mode,
  accountId,
  permissions,
  sessionControls,
  visibleNavItems,
  onNavigateTab,
}: {
  mode: 'workflow' | 'approvals' | 'payments' | 'assistant' | 'prices' | 'volume';
  accountId?: string;
  permissions: readonly string[];
  sessionControls?: SessionControls;
  visibleNavItems: readonly string[];
  onNavigateTab: (tab: string) => void;
}) {
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const title = {
    workflow: 'Cấu hình phê duyệt',
    approvals: 'Việc cần duyệt',
    payments: 'Thanh toán',
    assistant: 'Trợ lý tiến độ',
    prices: 'Bảng giá',
    volume: 'Sản lượng',
  }[mode];
  return (
    <div className="wf-page">
      <AppSidebar
        currentTab={mode}
        visibleItems={visibleNavItems}
        onNavigateTab={onNavigateTab}
        displayName={sessionControls?.displayName}
        roleTitle={title}
        sidebarOpen={sidebarOpen}
        onCloseSidebar={() => setSidebarOpen(false)}
      />
      <div className="wf-workspace">
        <header className="wf-topbar">
          <div className="wf-actions">
            <button
              type="button"
              className="wf-menu"
              aria-label="Mở điều hướng"
              onClick={() => setSidebarOpen(true)}
            >
              <Icon name="menu" size={18} />
            </button>
            <strong>{title}</strong>
          </div>
          {sessionControls && (
            <div className="wf-actions">
              <span>{sessionControls.displayName}</span>
              <button type="button" onClick={sessionControls.onChangePassword}>
                Đổi mật khẩu
              </button>
              <button type="button" onClick={sessionControls.onLogout}>
                Đăng xuất
              </button>
            </div>
          )}
        </header>
        <main className="wf-main">
          <h1>{title}</h1>
          {sessionControls?.logoutError && (
            <p className="wf-error" role="alert">
              {sessionControls.logoutError}
            </p>
          )}
          {mode === 'prices' || mode === 'volume' ? (
            <BPackageManagement key={mode} accountId={accountId} mode={mode} permissions={permissions} />
          ) : mode === 'payments' ? (
            <PaymentManagement accountId={accountId} permissions={permissions} />
          ) : mode === 'assistant' ? (
            <BusinessAssistant accountId={accountId} permissions={permissions} />
          ) : mode === 'workflow' ? (
            <WorkflowConfig />
          ) : (
            <ApprovalInbox accountId={accountId} permissions={permissions} />
          )}
        </main>
      </div>
    </div>
  );
}

function ApprovalInbox({
  accountId,
  permissions,
}: {
  accountId?: string;
  permissions: readonly string[];
}) {
  const [page, setPage] = useState(1);
  const [data, setData] = useState<ApprovalPage | null>(null);
  const [otherDocument, setOtherDocument] = useState<{ id: string; type: string } | null>(null);
  const [contract, setContract] = useState<ContractItem | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [reload, setReload] = useState(0);
  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    workflowGateway
      .inbox(page)
      .then((result) => {
        if (!active) return;
        const lastPage = Math.max(1, Math.ceil(result.totalCount / result.pageSize));
        if (page > lastPage) {
          setData(null);
          setPage(lastPage);
        } else {
          setData(result);
        }
      })
      .catch((cause) => {
        if (active)
          setError(cause instanceof Error ? cause.message : 'Không thể tải việc cần duyệt.');
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [page, reload]);

  async function open(id: string, type: string) {
    if (type !== 'Contract') {
      setOtherDocument({ id, type });
      return;
    }
    setLoading(true);
    setError('');
    try {
      setContract(await httpContractGateway.get(id));
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Không thể mở hồ sơ.');
    } finally {
      setLoading(false);
    }
  }
  function closeOtherDocument() {
    setOtherDocument(null);
    setReload((value) => value + 1);
  }
  return (
    <>
      {error && (
        <p className="wf-error" role="alert">
          {error}
        </p>
      )}
      {notice && <p role="status">{notice}</p>}
      {loading && <p role="status">Đang tải hồ sơ…</p>}
      {otherDocument ? (
        otherDocument.type === 'PriceList' ? (
          <PriceListReview accountId={accountId} permissions={permissions} id={otherDocument.id} onBack={closeOtherDocument} />
        ) :
        otherDocument.type === 'ContractAddendum' || otherDocument.type === 'ContractCancellation' ? (
          <ContractChangeDetail key={otherDocument.id} id={otherDocument.id} type={otherDocument.type}
            accountId={accountId} permissions={permissions} onBack={closeOtherDocument} />
        ) : otherDocument.type === 'PaymentCancellation' ? (
          <CancellationDetail
            key={otherDocument.id}
            id={otherDocument.id}
            accountId={accountId}
            permissions={permissions}
            onBack={closeOtherDocument}
          />
        ) : (
          <PaymentDetail
            key={otherDocument.id}
            id={otherDocument.id}
            accountId={accountId}
            permissions={permissions}
            onOpen={(id) => setOtherDocument({ id, type: 'PaymentStatement' })}
            onBack={closeOtherDocument}
          />
        )
      ) : contract ? (
        <ContractDetailView
          contract={contract}
          canUpdate={false}
          gateway={httpContractGateway}
          accountId={accountId}
          permissions={permissions}
          onBack={() => {
            setContract(null);
            setReload((value) => value + 1);
          }}
          onEdit={() => {}}
          onOpenContract={(link) => void open(link.id, 'Contract')}
          onRefreshContract={async () => {
            setContract(await httpContractGateway.get(contract.id));
          }}
          onBanner={(banner) => setNotice(banner.message)}
        />
      ) : (
        <section className="wf-panel">
          <div className="wf-panel__heading">
            <h2>Hồ sơ được giao cho bạn</h2>
            <button
              type="button"
              disabled={loading}
              onClick={() => setReload((value) => value + 1)}
            >
              Tải lại
            </button>
          </div>
          {!loading && data?.totalCount === 0 && (
            <p className="wf-muted">Bạn đang có 0 hồ sơ chờ quyết định.</p>
          )}
          <ul className="wf-inbox">
            {data?.items.map((item) => (
              <li key={item.id}>
                <div>
                  <strong>{item.documentCode}</strong>
                  <p className="wf-muted">
                    {item.steps.find((step) => step.status === 'Current')?.name} ·{' '}
                    {item.submittedByName} · {new Date(item.submittedAtUtc).toLocaleString('vi-VN')}
                  </p>
                </div>
                <button
                  type="button"
                  className="wf-primary"
                  disabled={loading}
                  onClick={() => void open(item.documentId, item.documentType)}
                >
                  Mở {item.documentCode}
                </button>
              </li>
            ))}
          </ul>
          {data && data.totalCount > 20 && (
            <div className="wf-actions">
              <button
                type="button"
                disabled={loading || page === 1}
                onClick={() => setPage((value) => value - 1)}
              >
                Trang trước
              </button>
              <span>
                Trang {page} / {Math.ceil(data.totalCount / 20)}
              </span>
              <button
                type="button"
                disabled={loading || page * 20 >= data.totalCount}
                onClick={() => setPage((value) => value + 1)}
              >
                Trang sau
              </button>
            </div>
          )}
        </section>
      )}
    </>
  );
}
