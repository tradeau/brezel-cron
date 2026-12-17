import { fetchJobs, fetchRuns, fetchLogTail, triggerJob } from './api';
import { formatDate, formatDuration, statusLabel } from './format';

function statusClass(exitCode: number | null): string {
  if (exitCode === null) return '';
  return exitCode === 0 ? 'ok' : 'err';
}

function durText(ms: number | null): string {
  return ms === null ? '-' : formatDuration(ms);
}

async function showLogs(name: string): Promise<void> {
  const section = document.querySelector<HTMLElement>('#logs-section')!;
  const pre = document.querySelector<HTMLElement>('#logs-content')!;
  document.querySelector('#logs-job')!.textContent = name;
  section.style.display = '';
  pre.textContent = 'loading...';
  const tail = await fetchLogTail(name);
  pre.textContent = tail.lines.length ? tail.lines.join('\n') : '(no log)';
  pre.scrollTop = pre.scrollHeight;
}

document.querySelector('#logs-close')?.addEventListener('click', () => {
  (document.querySelector('#logs-section') as HTMLElement).style.display = 'none';
});

async function renderJobs(): Promise<void> {
  const jobs = await fetchJobs();
  const tbody = document.querySelector<HTMLElement>('#jobs tbody')!;
  tbody.innerHTML = '';
  for (const j of jobs) {
    const tr = document.createElement('tr');
    const cls = statusClass(j.last_exit_code);
    tr.innerHTML = `
      <td><a href="#" data-job="${j.name}">${j.name}</a></td>
      <td><code>${j.schedule}</code></td>
      <td>${formatDate(j.next_run)}</td>
      <td class="${cls}">${statusLabel(j.last_exit_code)}</td>
      <td>${durText(j.last_duration_ms)}</td>
      <td><button class="run-now" data-job="${j.name}">run now</button></td>
    `;
    tbody.appendChild(tr);
  }
  tbody.querySelectorAll('a[data-job]').forEach(a => {
    a.addEventListener('click', e => {
      e.preventDefault();
      showLogs((a as HTMLElement).dataset['job']!).catch(console.error);
    });
  });
  tbody.querySelectorAll<HTMLButtonElement>('button.run-now').forEach(btn => {
    btn.addEventListener('click', async () => {
      btn.disabled = true;
      btn.textContent = '...';
      try {
        const started = await triggerJob(btn.dataset['job']!);
        btn.textContent = started ? 'sent' : 'still running';
        setTimeout(() => { btn.textContent = 'run now'; btn.disabled = false; }, 2000);
      } catch {
        btn.textContent = 'error';
        btn.disabled = false;
      }
    });
  });
}

async function renderRuns(): Promise<void> {
  const runs = await fetchRuns(50);
  const tbody = document.querySelector<HTMLElement>('#runs')!;
  const countEl = document.querySelector<HTMLElement>('#runs-count');
  tbody.innerHTML = '';
  if (countEl) countEl.textContent = `(${runs.length})`;
  if (runs.length === 0) {
    tbody.innerHTML = '<tr><td colspan="4">no runs yet</td></tr>';
    return;
  }
  for (const r of [...runs].reverse()) {
    const tr = document.createElement('tr');
    const cls = r.exit_code === 0 ? 'ok' : 'err';
    tr.innerHTML = `
      <td>${r.name}</td>
      <td>${formatDate(r.started_at)}</td>
      <td>${durText(r.duration_ms)}</td>
      <td class="${cls}">${r.exit_code}</td>
    `;
    tbody.appendChild(tr);
  }
}

async function refresh(): Promise<void> {
  document.querySelector('#status')!.textContent = 'refreshing...';
  await Promise.all([renderJobs(), renderRuns()]);
  document.querySelector('#status')!.textContent = `updated ${new Date().toLocaleTimeString()}`;
}

refresh().catch(e => {
  console.error('refresh failed', e);
  document.querySelector('#status')!.textContent = `error: ${e.message}`;
});

// auto refresh toutes les 30s
setInterval(() => refresh().catch(console.error), 30_000);
