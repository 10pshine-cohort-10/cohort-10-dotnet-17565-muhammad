import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { DashboardPage } from './DashboardPage';

const mockGetTaskSummary = vi.fn();
const mockGetTasks = vi.fn();

vi.mock('../context/AuthContext', () => ({
  useAuth: () => ({
    isAdmin: true,
    token: 'test-token',
  }),
}));

vi.mock('../hooks/useTaskRealtime', () => ({
  useTaskRealtime: vi.fn(),
}));

vi.mock('../api/tasksApi', () => ({
  getTaskSummary: (...args) => mockGetTaskSummary(...args),
  getTasks: (...args) => mockGetTasks(...args),
}));

describe('DashboardPage', () => {
  beforeEach(() => {
    mockGetTaskSummary.mockReset();
    mockGetTasks.mockReset();
  });

  it('renders Completed, In Progress, and Pending task counts for Admin', async () => {
    mockGetTaskSummary.mockResolvedValue({
      completedCount: 7,
      inProgressCount: 3,
      pendingCount: 5,
      totalCount: 15,
    });
    mockGetTasks.mockResolvedValue([
      {
        id: 101,
        title: 'Finalize CI workflow',
        category: 'DevOps',
        priority: 'High',
        status: 'InProgress',
        dueDate: '2027-05-01T00:00:00Z',
      },
    ]);

    render(
      <MemoryRouter>
        <DashboardPage />
      </MemoryRouter>,
    );

    expect(await screen.findByText('Finalize CI workflow')).toBeInTheDocument();
    expect(screen.getByText('Showing all tasks across the workspace.')).toBeInTheDocument();
    expect(screen.getByText('7')).toBeInTheDocument();
    expect(screen.getByText('3')).toBeInTheDocument();
    expect(screen.getByText('5')).toBeInTheDocument();
  });
});
