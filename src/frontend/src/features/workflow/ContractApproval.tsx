import type { ContractItem } from '../contracts/contractGateway';
import { ApprovalProgress } from './ApprovalProgress';
import { workflowGateway, type Approval, type WorkflowGateway } from './workflowGateway';

export function ContractApproval({
  contract,
  accountId,
  permissions,
  onRefresh,
  gateway = workflowGateway,
}: {
  contract: ContractItem;
  accountId?: string;
  permissions: readonly string[];
  onRefresh: () => Promise<void>;
  gateway?: WorkflowGateway;
}) {
  return (
    <ApprovalProgress
      contract={contract}
      accountId={accountId}
      permissions={permissions}
      submitPermission="CONTRACT_SUBMIT"
      onRefresh={onRefresh}
      gateway={gateway}
      renderSnapshot={(row) => {
        const instance = row as Approval;
        return (
          <details className="wf-snapshot">
            <summary>Nội dung đã trình</summary>
            <dl>
              <dt>Khách hàng</dt>
              <dd>{instance.documentSnapshot.customer.name}</dd>
              <dt>Thời hạn</dt>
              <dd>
                {instance.documentSnapshot.startDate} – {instance.documentSnapshot.endDate}
              </dd>
              <dt>Giá trị</dt>
              <dd>
                {instance.documentSnapshot.value.toLocaleString('vi-VN')}{' '}
                {instance.documentSnapshot.currencyCode}
              </dd>
              <dt>Điều khoản thanh toán</dt>
              <dd>{instance.documentSnapshot.paymentTerms}</dd>
              <dt>Nội dung dịch vụ</dt>
              <dd>{instance.documentSnapshot.serviceTerms}</dd>
              <dt>Số kỳ thanh toán</dt>
              <dd>{instance.documentSnapshot.paymentPeriods}</dd>
            </dl>
            <ul>
              {instance.documentSnapshot.attachments.map((file) => (
                <li key={file.id}>
                  <a
                    href={gateway.historicalFileUrl(contract.id, instance.id, file.id)}
                    target="_blank"
                    rel="noreferrer"
                  >
                    {file.fileName}
                  </a>
                </li>
              ))}
            </ul>
          </details>
        );
      }}
    />
  );
}
