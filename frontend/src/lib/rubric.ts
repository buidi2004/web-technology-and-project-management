import type { Criterion } from '@/data/types';

/** Rubric chuẩn doanh nghiệp — khớp 100% EvaluationService.TemplateFor(EvaluatorRole.Company) (tổng 100%). */
function companyCriteria(scores: number[] = []): Criterion[] {
  const labels: [string, number][] = [
    ['Chuyên cần, kỷ luật', 20],
    ['Thái độ, tinh thần học hỏi', 20],
    ['Kiến thức, kỹ năng chuyên môn', 30],
    ['Kết quả công việc', 20],
    ['Giao tiếp, làm việc nhóm', 10],
  ];
  return labels.map(([label, weight], idx) => ({
    label,
    weight,
    score: scores[idx] ?? 8,
  }));
}

/** Rubric chuẩn điểm quá trình GVHD (TTCS) — khớp EvaluationService.TemplateFor(EvaluatorRole.LecturerProcess). */
function lecturerProcessCriteria(scores: number[] = []): Criterion[] {
  return [
    {
      label: 'Quá trình thực tập',
      weight: 100,
      score: scores[0] ?? 8,
    },
  ];
}

/** Rubric chuẩn điểm báo cáo GVHD & Phản biện GVPB — khớp EvaluationService.TemplateFor(LecturerReport / Reviewer). */
function lecturerCriteria(scores: number[] = []): Criterion[] {
  const labels: [string, number][] = [
    ['Hiểu biết về đơn vị và công việc', 20],
    ['Nội dung chuyên môn, giải quyết vấn đề', 40],
    ['Hình thức trình bày, đúng mẫu', 20],
    ['Bài học rút ra, đề xuất', 20],
  ];
  return labels.map(([label, weight], idx) => ({
    label,
    weight,
    score: scores[idx] ?? 8,
  }));
}

/** BR-27: Điểm thành phần rubric giữ 2 chữ số thập phân (half-up). */
function average(criteria: Criterion[]): number {
  const totalWeight = criteria.reduce((sum, item) => sum + item.weight, 0);
  if (!totalWeight) return 0;
  const weighted = criteria.reduce((sum, item) => sum + item.score * item.weight, 0);
  return Math.round((weighted / totalWeight) * 100) / 100;
}

export const criteriaTemplates = {
  companyCriteria,
  lecturerProcessCriteria,
  lecturerCriteria,
  average,
};
