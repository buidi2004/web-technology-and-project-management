import { Pressable, StyleSheet, Text, View } from 'react-native';
import type { InternshipDto } from '../../api/types';
import { Badge } from '../../components/Badge';
import {
  formatDate,
  formatScore,
  internshipStatusLabels,
  internshipStatusTones,
  internshipTypeLabels,
} from '../../lib/format';
import { colors } from '../../lib/theme';

interface ActivityCardProps {
  internship: InternshipDto;
  showStudent?: boolean;
  onOpen: () => void;
}

export function ActivityCard({ internship, showStudent = false, onOpen }: ActivityCardProps) {
  return (
    <Pressable onPress={onOpen} style={({ pressed }) => [styles.card, pressed && styles.pressed]}>
      <View style={styles.topRow}>
        <Badge
          label={internshipStatusLabels[internship.status] ?? internship.status}
          tone={internshipStatusTones[internship.status] ?? 'gray'}
        />
        <Badge
          label={internship.internshipType === 'Tttn' ? 'TTTN' : 'TTCS'}
          tone={internship.internshipType === 'Tttn' ? 'purple' : 'blue'}
        />
      </View>

      <Text style={styles.title}>{internship.positionTitle || 'Thực tập sinh chuyên ngành'}</Text>
      <Text style={styles.company}>{internship.companyName || 'Chờ Khoa phân công đơn vị'}</Text>

      <View style={styles.meta}>
        <Text style={styles.metaText}>Đợt: {internship.periodName || internshipTypeLabels[internship.internshipType]}</Text>
        {showStudent && (
          <Text style={styles.metaText}>
            Sinh viên: {internship.studentName} ({internship.studentCode})
          </Text>
        )}
        {internship.lecturerName ? (
          <Text style={styles.metaText}>GVHD: {internship.lecturerName}</Text>
        ) : null}
        <Text style={styles.metaText}>
          Thời gian: {formatDate(internship.startDate)} → {formatDate(internship.endDate)}
        </Text>
      </View>

      <View style={styles.footer}>
        <Text style={styles.scoreLabel}>
          Kết quả:{' '}
          <Text style={styles.scoreValue}>
            {internship.isScorePublished ? formatScore(internship.finalScore) : 'Chưa công bố'}
          </Text>
        </Text>
        <Text style={styles.detailLink}>Chi tiết nhật ký &amp; lịch họp →</Text>
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  card: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 15,
    gap: 8,
  },
  pressed: { opacity: 0.88 },
  topRow: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: 8 },
  title: { fontSize: 16, fontWeight: '800', color: colors.text },
  company: { fontSize: 13.5, fontWeight: '700', color: colors.primary },
  meta: { gap: 3, marginTop: 2 },
  metaText: { fontSize: 12.5, color: colors.muted },
  footer: {
    marginTop: 4,
    paddingTop: 8,
    borderTopWidth: 1,
    borderTopColor: colors.border,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 8,
  },
  scoreLabel: { fontSize: 12, color: colors.muted },
  scoreValue: { fontWeight: '800', color: colors.text },
  detailLink: { fontSize: 12, fontWeight: '700', color: colors.primary },
});
