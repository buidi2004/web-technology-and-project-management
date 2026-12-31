import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { participationsApi } from '../../api/participations';
import { Badge } from '../../components/Badge';
import { Button } from '../../components/Button';
import { EmptyState } from '../../components/EmptyState';
import { ErrorNotice } from '../../components/ErrorNotice';
import { LoadingScreen } from '../../components/LoadingScreen';
import { Screen } from '../../components/Screen';
import { useAsyncData } from '../../hooks/useAsyncData';
import {
  formatDate,
  formatDateTime,
  formatScore,
  internshipStatusLabels,
  internshipStatusTones,
  internshipTypeLabels,
  weeklyLogStatusLabels,
} from '../../lib/format';
import { colors } from '../../lib/theme';

interface ActivityDetailScreenProps {
  internshipId: string;
}

export function ActivityDetailScreen({ internshipId }: ActivityDetailScreenProps) {
  const { data, loading, error, reload } = useAsyncData(async () => {
    const [internship, logs, meetings, certificates] = await Promise.all([
      participationsApi.internshipDetail(internshipId),
      participationsApi.logs(internshipId).catch(() => []),
      participationsApi.meetings(internshipId).catch(() => []),
      participationsApi.certificates().catch(() => []),
    ]);

    const certificate = certificates.find(
      (c) =>
        c.internshipId === internshipId &&
        c.recordType === 'Certificate' &&
        c.status !== 'Revoked',
    );

    return { internship, logs, meetings, certificate };
  }, [internshipId]);

  if (loading && !data) return <LoadingScreen label="Đang tải hồ sơ, lịch họp & nhật ký..." />;

  const internship = data?.internship;

  return (
    <Screen refreshing={loading} onRefresh={() => void reload()}>
      <Pressable
        onPress={() => (router.canGoBack() ? router.back() : router.replace('/'))}
        hitSlop={8}
      >
        <Text style={styles.back}>← Quay lại danh sách</Text>
      </Pressable>

      {error && <ErrorNotice message={error} onRetry={() => void reload()} />}

      {internship && (
        <>
          <View style={styles.card}>
            <View style={styles.badgeRow}>
              <Badge
                label={internshipStatusLabels[internship.status] ?? internship.status}
                tone={internshipStatusTones[internship.status] ?? 'gray'}
              />
              <Badge
                label={internshipTypeLabels[internship.internshipType]}
                tone={internship.internshipType === 'Tttn' ? 'purple' : 'blue'}
              />
            </View>
            <Text style={styles.title}>{internship.positionTitle || 'Thực tập sinh chuyên ngành'}</Text>
            <Text style={styles.company}>{internship.companyName || 'Chờ phân công doanh nghiệp'}</Text>

            <View style={styles.infoBlock}>
              <Text style={styles.infoLine}>
                <Text style={styles.infoKey}>Sinh viên: </Text>
                {internship.studentName} ({internship.studentCode})
              </Text>
              <Text style={styles.infoLine}>
                <Text style={styles.infoKey}>Đợt thực tập: </Text>
                {internship.periodName}
              </Text>
              <Text style={styles.infoLine}>
                <Text style={styles.infoKey}>Địa điểm: </Text>
                {internship.workAddress || '—'}
              </Text>
              <Text style={styles.infoLine}>
                <Text style={styles.infoKey}>Thời gian: </Text>
                {formatDate(internship.startDate)} → {formatDate(internship.endDate)}
              </Text>
              <Text style={styles.infoLine}>
                <Text style={styles.infoKey}>GVHD: </Text>
                {internship.lecturerName ?? 'Chưa phân công'}
              </Text>
              {internship.reviewerName ? (
                <Text style={styles.infoLine}>
                  <Text style={styles.infoKey}>GVPB: </Text>
                  {internship.reviewerName}
                </Text>
              ) : null}
              <Text style={styles.infoLine}>
                <Text style={styles.infoKey}>Mentor DN: </Text>
                {internship.mentorName || '—'} {internship.mentorEmail ? `(${internship.mentorEmail})` : ''}
              </Text>
            </View>
          </View>

          <View style={styles.card}>
            <Text style={styles.sectionTitle}>Kết quả đánh giá &amp; Chứng nhận số</Text>
            {internship.isScorePublished ? (
              <View style={styles.scoreGrid}>
                <Text style={styles.infoLine}>
                  <Text style={styles.infoKey}>Điểm Doanh nghiệp: </Text>
                  {formatScore(internship.companyScore)}
                </Text>
                <Text style={styles.infoLine}>
                  <Text style={styles.infoKey}>Điểm Quá trình (GVHD): </Text>
                  {formatScore(internship.processScore)}
                </Text>
                <Text style={styles.infoLine}>
                  <Text style={styles.infoKey}>Điểm Báo cáo (GVHD): </Text>
                  {formatScore(internship.reportScore)}
                </Text>
                {internship.reviewerScore !== null && internship.reviewerScore !== undefined ? (
                  <Text style={styles.infoLine}>
                    <Text style={styles.infoKey}>Điểm Phản biện (GVPB): </Text>
                    {formatScore(internship.reviewerScore)}
                  </Text>
                ) : null}
                <Text style={styles.finalScore}>
                  Điểm tổng kết: {formatScore(internship.finalScore)}
                </Text>
              </View>
            ) : (
              <Text style={styles.mutedText}>
                Điểm thực tập sẽ hiển thị sau khi Khoa hoàn tất chấm rubric và công bố điểm chính thức.
              </Text>
            )}

            {data?.certificate && (
              <View style={styles.certBox}>
                <Badge label={`Chứng nhận Blockchain (${data.certificate.status})`} tone="green" />
                <Text style={styles.mono}>RecordId: {data.certificate.recordId}</Text>
                <Button
                  title="Kiểm tra chứng nhận này trên Blockchain"
                  variant="ghost"
                  small
                  onPress={() => router.push({ pathname: '/scan', params: { code: data.certificate!.recordId } })}
                />
              </View>
            )}
          </View>

          <Text style={styles.heading}>Lịch họp hướng dẫn ({data?.meetings.length ?? 0})</Text>
          {!data || data.meetings.length === 0 ? (
            <EmptyState
              title="Chưa có lịch họp hướng dẫn"
              description="Giảng viên hướng dẫn sẽ lên lịch họp định kỳ tại đây."
            />
          ) : (
            <View style={styles.list}>
              {data.meetings.map((m) => (
                <View key={m.id} style={styles.itemCard}>
                  <Text style={styles.itemTitle}>{m.agenda}</Text>
                  <Text style={styles.infoLine}>
                    <Text style={styles.infoKey}>Thời gian: </Text>
                    {formatDateTime(m.scheduledAt)}
                  </Text>
                  <Text style={styles.infoLine}>
                    <Text style={styles.infoKey}>Địa điểm / Link: </Text>
                    {m.locationOrLink}
                  </Text>
                  {m.minutes ? (
                    <Text style={styles.commentBox}>Biên bản: {m.minutes}</Text>
                  ) : null}
                </View>
              ))}
            </View>
          )}

          <Text style={styles.heading}>Nhật ký thực tập tuần ({data?.logs.length ?? 0})</Text>
          {!data || data.logs.length === 0 ? (
            <EmptyState
              title="Chưa có nhật ký tuần"
              description="Nhật ký thực tập hàng tuần của sinh viên và nhận xét của Mentor/GVHD sẽ đồng bộ tại đây."
            />
          ) : (
            <View style={styles.list}>
              {data.logs.map((log) => (
                <View key={log.id} style={styles.itemCard}>
                  <View style={styles.badgeRow}>
                    <Text style={styles.itemTitle}>Tuần {log.weekNo}</Text>
                    <View style={styles.inlineBadges}>
                      {log.isLate && <Badge label="Nộp trễ" tone="amber" />}
                      {log.mentorConfirmed && <Badge label="Mentor xác nhận" tone="green" />}
                      <Badge
                        label={weeklyLogStatusLabels[log.status] ?? log.status}
                        tone={
                          log.status === 'Approved'
                            ? 'green'
                            : log.status === 'NeedsRevision' || log.status === 'Late'
                              ? 'amber'
                              : 'blue'
                        }
                      />
                    </View>
                  </View>
                  <Text style={styles.infoLine}>
                    <Text style={styles.infoKey}>Công việc: </Text>
                    {log.tasksDone}
                  </Text>
                  <Text style={styles.infoLine}>
                    <Text style={styles.infoKey}>Kết quả: </Text>
                    {log.results}
                  </Text>
                  {log.lecturerComment ? (
                    <Text style={styles.commentBox}>Nhận xét GVHD: {log.lecturerComment}</Text>
                  ) : null}
                </View>
              ))}
            </View>
          )}
        </>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  back: { fontSize: 14, fontWeight: '700', color: colors.muted, marginBottom: 10 },
  card: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 15,
    gap: 8,
    marginBottom: 12,
  },
  badgeRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    flexWrap: 'wrap',
    gap: 8,
  },
  inlineBadges: { flexDirection: 'row', flexWrap: 'wrap', gap: 6 },
  title: { fontSize: 19, fontWeight: '800', color: colors.text },
  company: { fontSize: 14.5, fontWeight: '700', color: colors.primary },
  infoBlock: { gap: 4, marginTop: 4 },
  infoLine: { fontSize: 13, color: colors.text, lineHeight: 19 },
  infoKey: { fontWeight: '700', color: colors.muted },
  sectionTitle: { fontSize: 15, fontWeight: '800', color: colors.text },
  scoreGrid: { gap: 4 },
  finalScore: { fontSize: 15, fontWeight: '800', color: colors.primary, marginTop: 4 },
  mutedText: { fontSize: 12.5, color: colors.muted, lineHeight: 18 },
  certBox: {
    marginTop: 6,
    paddingTop: 10,
    borderTopWidth: 1,
    borderTopColor: colors.border,
    gap: 8,
  },
  mono: { fontSize: 11, color: colors.muted },
  heading: { fontSize: 15.5, fontWeight: '800', color: colors.text, marginTop: 4, marginBottom: 8 },
  list: { gap: 10, marginBottom: 14 },
  itemCard: {
    backgroundColor: colors.surface,
    borderRadius: 14,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 13,
    gap: 5,
  },
  itemTitle: { fontSize: 14, fontWeight: '800', color: colors.text },
  commentBox: {
    marginTop: 4,
    backgroundColor: colors.primarySoft,
    color: colors.primaryDark,
    padding: 8,
    borderRadius: 8,
    fontSize: 12.5,
  },
});
