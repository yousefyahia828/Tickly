import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { progressApi } from '../../api';
import { errorMessage } from '../../api/client';
import Icon from '../../Components/Icon';

const dateLabel = (value) => new Intl.DateTimeFormat(undefined, {
  weekday: 'long', month: 'long', day: 'numeric', year: 'numeric',
}).format(new Date(value));
const dateKey = (value) => new Date(value).toLocaleDateString();
const dateTime = (value) => new Intl.DateTimeFormat(undefined, {
  hour: 'numeric', minute: '2-digit',
}).format(new Date(value));

export default function History() {
  const [items, setItems] = useState([]);
  const [cursor, setCursor] = useState(null);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async (next = null) => {
    if (next) setLoadingMore(true); else setLoading(true);
    try {
      const result = await progressApi.history({ cursor: next, limit: 20 });
      setItems((previous) => next ? [...previous, ...result.items] : result.items);
      setCursor(result.nextCursor);
      setError('');
    } catch (e) { setError(errorMessage(e)); }
    finally { setLoading(false); setLoadingMore(false); }
  }, []);

  useEffect(() => { load(); }, [load]);

  const groups = items.reduce((all, item) => {
    const key = dateKey(item.createdOnUtc);
    if (!all.length || all[all.length - 1].key !== key) all.push({ key, label: dateLabel(item.createdOnUtc), items: [] });
    all[all.length - 1].items.push(item);
    return all;
  }, []);

  return (
    <>
      <div className="page-head history-head">
        <div><p className="eyebrow">YOUR PROGRESS</p><h1>History</h1><p className="muted">A record of the points you’ve earned along the way.</p></div>
        <div className="history-total"><span className="history-total-icon"><Icon name="history" /></span><span><strong>{items.length}</strong><small>Loaded events</small></span></div>
      </div>

      {error && <div className="form-error" role="alert">{error} <button className="link-btn" type="button" onClick={() => load()}>Try again</button></div>}

      {groups.length > 0 ? (
        <div className="history-feed">
          {groups.map((group) => (
            <section className="history-day" key={group.key}>
              <h2>{group.label}</h2>
              <div className="history-list">
                {group.items.map((item) => {
                  const completed = item.type === 'todo.completed';
                  return (
                    <article className={`history-entry ${completed ? 'earned' : 'deducted'}`} key={item.id}>
                      <span className="history-entry-icon"><Icon name={completed ? 'check' : 'alert'} /></span>
                      <div className="history-entry-main">
                        <strong>{item.description}</strong>
                        {item.todoTitle && <span className="history-todo">{item.todoTitle}</span>}
                        <time>{dateTime(item.createdOnUtc)}</time>
                      </div>
                      <span className="history-points">{item.points > 0 ? '+' : ''}{item.points} <small>pts</small></span>
                    </article>
                  );
                })}
              </div>
            </section>
          ))}
        </div>
      ) : !loading && !error ? (
        <section className="history-empty panel">
          <span className="history-empty-icon"><Icon name="history" /></span>
          <h2>Your story starts here</h2>
          <p className="muted">Complete a todo to earn points. Every scoring event will show up here.</p>
          <Link className="btn primary" to="/todos">Explore your todos <Icon name="arrow" /></Link>
        </section>
      ) : loading ? <p className="empty panel">Loading your history…</p> : null}

      {cursor && <div className="pager"><button type="button" className="btn" disabled={loadingMore} onClick={() => load(cursor)}>{loadingMore ? 'Loading…' : 'Load older activity'} <Icon name="arrow" /></button></div>}
    </>
  );
}
