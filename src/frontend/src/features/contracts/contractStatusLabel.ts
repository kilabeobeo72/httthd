import type { ContractStatus } from './contractGateway';

export function contractStatusLabel(status: ContractStatus): string {
  return status === 'RevisionRequested' ? 'Revision Requested' : status;
}
