import { useEffect } from 'react';
import { Link } from 'react-router-dom';

export default function PublicShell({ title, children }) {
  useEffect(() => { document.body.setAttribute('data-on', 'true'); }, []);
  return (
    <div className="public">
      <div className="panel public-card stack">
        <Link to="/" className="brand">Tickly</Link>
        <h1>{title}</h1>
        {children}
      </div>
    </div>
  );
}
