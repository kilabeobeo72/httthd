import React from 'react';
import { createRoot } from 'react-dom/client';
import { AuthApp } from './features/auth/AuthApp';
import { httpGateway } from './features/auth/httpGateway';
import './shared/styles/fonts.css';
import './shared/styles/tokens.css';
import './shared/styles/global.css';

createRoot(document.getElementById('root')!).render(<React.StrictMode><AuthApp gateway={httpGateway}/></React.StrictMode>);
