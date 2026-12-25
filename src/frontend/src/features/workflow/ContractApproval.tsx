import type { ContractItem } from '../contracts/contractGateway';
import { ApprovalProgress } from './ApprovalProgress';
import { workflowGateway, type WorkflowGateway } from './workflowGateway';

export function ContractApproval({
  contract,
  accountId,
  permissions,
  onEdit,
  onRefresh,
  gateway = workflowGateway,
}: {
  contract: ContractItem;
  accountId?: string;
  permissions: readonly string[];
  onEdit?: () => void;
  onRefresh: () => Promise<void>;
  gateway?: WorkflowGateway;
}) {
  return (
    <ApprovalProgress
      contract={contract}
      accountId={accountId}
      permissions={permissions}
      submitPermission="CONTRACT_SUBMIT"
      onEdit={onEdit}
      onRefresh={onRefresh}
      gateway={gateway}
    />
  );
}
