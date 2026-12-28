import { watchWork } from './watchWork';
import { PersonalTasks, type WorkItem } from './PersonalTasks';
import { approvalTask } from './approvalTask';
import { errorText } from '../userError';
import { personName, workflowName } from '../displayText';
import { useEffect, useState } from 'react';
import { AppSidebar } from '../../shared/ui/AppSidebar';
import { Icon } from '../../shared/ui/Icon';
import type { SessionControls } from '../users/UserManagement';
import { WorkflowConfig } from './WorkflowConfig';
import { workflowGateway, type ApprovalPage } from './workflowGateway';
import './workflow.css';
import { PaymentManagement } from '../payments/PaymentManagement';
import { BusinessAssistant } from '../business-assistant/BusinessAssistant';
import { BPackageManagement } from '../pricing/BPackageManagement';
import { SigningManagement } from '../signing/SigningManagement';

export function WorkflowManagement({
  initialWork,
  mode,
  accountId,
  permissions,
  sessionControls,
  visibleNavItems,
  onNavigateTab,
}: {
  initialWork?: WorkItem;
  mode: 'workflow' | 'approvals' | 'payments' | 'signing' | 'assistant' | 'prices' | 'volume';
  accountId?: string;
  permissions: readonly string[];
  sessionControls?: SessionControls;
  visibleNavItems: readonly string[];
  onNavigateTab: (tab: string, work?: WorkItem) => void;
}) {
  const [workKey, setWorkKey] = useState(0);
  const [sidebarOpen, setSidebarOpen] = useState(false);
  return (
    <div className="wf-page">
      <AppSidebar
        currentTab={mode}
        visibleItems={visibleNavItems}
        onNavigateTab={tab => {
          if (tab === 'approvals' && mode === tab) setWorkKey(n => n + 1);
          onNavigateTab(tab);
        }}
        displayName={sessionControls?.displayName}
        roleTitle=""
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
          </div>
          {sessionControls && (
            <div className="wf-actions">
              <span className="wf-user">{sessionControls.displayName}</span>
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
          {sessionControls?.logoutError && (
            <p className="wf-error" role="alert">
              {sessionControls.logoutError}
            </p>
          )}
          {mode === 'prices' || mode === 'volume' ? (
            <BPackageManagement initialWork={initialWork} key={mode} accountId={accountId} mode={mode} permissions={permissions} />
          ) : mode === 'payments' ? (
            <PaymentManagement initialWork={initialWork} accountId={accountId} permissions={permissions} />
          ) : mode === 'signing' ? (
            <SigningManagement permissions={permissions} />
          ) : mode === 'assistant' ? (
            <BusinessAssistant accountId={accountId} permissions={permissions} />
          ) : mode === 'workflow' ? (
            <WorkflowConfig />
          ) : (
            <ApprovalInbox key={workKey} onNavigateTab={onNavigateTab} permissions={permissions} />
          )}
        </main>
      </div>
    </div>
  );
}

function inboxSubject(snapshot: unknown) {
  if (!snapshot || typeof snapshot !== 'object') return '';
  if ('customerName' in snapshot && typeof snapshot.customerName === 'string') return snapshot.customerName;
  if ('customer' in snapshot && snapshot.customer && typeof snapshot.customer === 'object' &&
      'name' in snapshot.customer && typeof snapshot.customer.name === 'string') return snapshot.customer.name;
  if ('contractCode' in snapshot && typeof snapshot.contractCode === 'string') return snapshot.contractCode;
  if ('serviceName' in snapshot && typeof snapshot.serviceName === 'string') return snapshot.serviceName;
  return '';
}

function ApprovalInbox({
  onNavigateTab,
  permissions,
}: {
  onNavigateTab: (tab: string, work: WorkItem) => void;
  permissions: readonly string[];
}) {
  const canApprove = permissions.includes('APPROVAL_ACTION') &&
    permissions.some(p => ['CONTRACT_VIEW', 'PRICELIST_VIEW', 'PAYMENT_VIEW'].includes(p));
  const [page, setPage] = useState(1);
  const [data, setData] = useState<ApprovalPage | null>(null);
  const [inboxError, setInboxError] = useState('');

  useEffect(() => {
    if (!canApprove) return;
    return watchWork(
      () => workflowGateway.inbox(page),
      result => {
        setInboxError('');
        const lastPage = Math.max(1, Math.ceil(result.totalCount / result.pageSize));
        if (page > lastPage) {
          setData(null);
          setPage(lastPage);
        } else {
          setData(result);
        }
      },
      cause => setInboxError(errorText(cause, 'Không thể tải hồ sơ chờ duyệt.')),
    );
  }, [page, canApprove]);

  function open(item: WorkItem) {
    const tab = item.type.startsWith('Contract') ? 'contracts'
      : item.type === 'PriceList' ? 'prices'
      : item.type.startsWith('Volume') ? 'volume' : 'payments';
    onNavigateTab(tab, item);
  }
  return (
    <section className="wf-panel">
      {canApprove && inboxError && <p className="wf-error" role="alert">{inboxError}</p>}
      {canApprove && !data && !inboxError && <p role="status">Đang tải hồ sơ…</p>}
      {canApprove && !!data?.totalCount && <section className="my-work">
        <h2>Chờ tôi duyệt{data && ' (' + data.totalCount + ')'}</h2>
        <ul className="wf-inbox">
          {data?.items.map((item) => (
            <li key={item.id}>
              <div>
                <strong>{approvalTask(item.documentType)} · {item.documentCode}</strong>
                <div>{inboxSubject(item.documentSnapshot)}</div>
                <p className="wf-muted">
                  {workflowName(item.steps.find((step) => step.status === 'Current')?.name ?? 'Chưa xác định')} ·{' '}
                  Người trình · {personName(item.submittedByName)} · {new Date(item.submittedAtUtc).toLocaleString('vi-VN')}
                </p>
              </div>
              <button
                type="button"
                className="wf-primary"
                aria-label={'Mở ' + item.documentCode}
                onClick={() => open({ id: item.documentId, type: item.documentType,
                  code: item.documentCode, subject: inboxSubject(item.documentSnapshot), action: 'Approve' })}
              >
                Mở
              </button>
            </li>
          ))}
        </ul>
        {data && data.totalCount > 20 && (
          <div className="wf-actions">
            <button
              type="button"
              disabled={page === 1}
              onClick={() => { setData(null); setPage(value => value - 1); }}
            >
              Trang trước
            </button>
            <span>
              Trang {page} / {Math.ceil(data.totalCount / 20)}
            </span>
            <button
              type="button"
              disabled={page * 20 >= data.totalCount}
              onClick={() => { setData(null); setPage(value => value + 1); }}
            >
              Trang sau
            </button>
          </div>
        )}
      </section>}
      <PersonalTasks hasApprovals={canApprove && (!data || !!data.totalCount)} open={open} />
    </section>
  );
}
