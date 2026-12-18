import React from 'react';
import ReactDOM from 'react-dom/client';
import App from './App.jsx';
import './Styles/global.scss';
import './Styles/scrollbar.scss';
import './Styles/app.scss';
import './Styles/pomodoro.scss';
import './Styles/sessions.scss';
import { applyBrand } from './brand';

applyBrand();

ReactDOM.createRoot(document.getElementById('root')).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>
);
