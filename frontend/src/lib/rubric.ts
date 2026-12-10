import type { Criterion } from '@/data/types';

function companyCriteria(scores: number[]): Criterion[] {
  const labels: [string, number][] = [
    ['Ý thức kỷ luật, chuyên cần', 25],
    ['Kỹ năng chuyên môn & thực hành', 35],
    ['Tinh thần phối hợp & giao tiếp', 20],
    ['Kết quả công việc được giao', 20],
  ];
  return labels.map(([label, weight], idx) => ({
    label,
    weight,
    score: scores[idx] ?? 8,
  }));
}

function lecturerCriteria(scores: number[]): Criterion[] {
  const labels: [string, number][] = [
    ['Tính đầy đủ & đúng hạn của nhật ký', 25],
    ['Nội dung & cấu trúc báo cáo', 35],
    ['Kỹ năng trình bày & phản biện', 25],
    ['Thái độ hợp tác với giảng viên', 15],
  ];
  return labels.map(([label, weight], idx) => ({
    label,
    weight,
    score: scores[idx] ?? 8,
  }));
}

function average(criteria: Criterion[]): number {
  const totalWeight = criteria.reduce((sum, item) => sum + item.weight, 0);
  if (!totalWeight) return 0;
  const weighted = criteria.reduce((sum, item) => sum + item.score * item.weight, 0);
  return Math.round((weighted / totalWeight) * 10) / 10;
}

export const criteriaTemplates = {
  companyCriteria,
  lecturerCriteria,
  average,
};
