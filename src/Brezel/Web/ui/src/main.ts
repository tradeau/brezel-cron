import { fetchJobs } from './api';

async function renderJobs(): Promise<void> {
  const jobs = await fetchJobs();
  const tbody = document.querySelector<HTMLElement>('#jobs tbody')!;
  tbody.innerHTML = '';
  for (const j of jobs) {
    const tr = document.createElement('tr');
    tr.innerHTML = `
      <td>${j.name}</td>
      <td><code>${j.schedule}</code></td>
      <td>${j.next_run}</td>
      <td>-</td>
      <td>-</td>
    `;
    tbody.appendChild(tr);
  }
}

renderJobs().catch(e => console.error('failed to load jobs', e));
