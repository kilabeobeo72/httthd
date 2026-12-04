import React from 'react';
import { createRoot } from 'react-dom/client';
import { AuthApp } from './features/auth/AuthApp';
import { httpGateway } from './features/auth/httpGateway';
import { httpUserGateway } from './features/users/httpUserGateway';
import { httpRoleGateway } from './features/roles/httpRoleGateway';
import { httpCustomerGateway } from './features/customers/httpCustomerGateway';
import { httpContractGateway } from './features/contracts/httpContractGateway';
import './shared/styles/fonts.css';
import './shared/styles/tokens.css';
import './shared/styles/global.css';

const root = createRoot(document.getElementById('root')!);
if (import.meta.env.DEV && new URLSearchParams(window.location.search).get('preview') === 'users') {
  void import('./features/users-preview/UserManagementPreview').then(({ UserManagementPreview }) =>
    root.render(<React.StrictMode><UserManagementPreview/></React.StrictMode>));
} else {
  root.render(
    <React.StrictMode>
      <AuthApp
        gateway={httpGateway}
        userGateway={httpUserGateway}
        roleGateway={httpRoleGateway}
        customerGateway={httpCustomerGateway}
        contractGateway={httpContractGateway}
      />
    </React.StrictMode>,
  );
}
