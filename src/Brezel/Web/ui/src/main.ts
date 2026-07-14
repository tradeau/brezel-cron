// bonne fete nationale
import { fetchJobs, fetchRuns } from './api';

function statusClass(exitCode: number | null): string {
  if (exitCode === null) return '';
  return exitCode === 0 ? 'ok' : 'err';
}

function statusText(exitCode: number | null): string {
  if (exitCode === null) return '-';
  return exitCode === 0 ? 'ok' : `exit ${exitCode}`;
}

function durText(ms: number | null): string {
  if (ms === null) return '-';
  const s = Math.round(ms / 1000);
  if (s < 60) return `${s}s`;
  return `${Math.floor(s / 60)}m${String(s % 60).padStart(2, '0')}s`;
}

async function renderJobs(): Promise<void> {
  const jobs = await fetchJobs();
  const tbody = document.querySelector<HTMLElement>('#jobs tbody')!;
  tbody.innerHTML = '';
  for (const j of jobs) {
    const tr = document.createElement('tr');
    const cls = statusClass(j.last_exit_code);
    tr.innerHTML = `
      <td>${j.name}</td>
      <td><code>${j.schedule}</code></td>
      <td>${j.next_run}</td>
      <td class="${cls}">${statusText(j.last_exit_code)}</td>
      <td>${durText(j.last_duration_ms)}</td>
    `;
    tbody.appendChild(tr);
  }
}

async function renderRuns(): Promise<void> {
  const runs = await fetchRuns(20);
  const ul = document.querySelector<HTMLElement>('#runs')!;
  ul.innerHTML = '';
  if (runs.length === 0) {
    ul.innerHTML = '<li>no runs yet</li>';
    return;
  }
  for (const r of [...runs].reverse()) {
    const li = document.createElement('li');
    const cls = r.exit_code === 0 ? 'ok' : 'err';
    li.innerHTML = `<span class="${cls}">[${r.exit_code === 0 ? 'ok' : 'err'}]</span> ${r.name} &mdash; ${r.started_at} (${durText(r.duration_ms)})`;
    ul.appendChild(li);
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
