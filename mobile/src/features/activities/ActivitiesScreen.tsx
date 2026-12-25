import * as Linking from 'expo-linking';
import { router } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { activitiesApi } from '../../api/activities';
import { getErrorMessage } from '../../api/client';
import { participationsApi } from '../../api/participations';
import { Badge } from '../../components/Badge';
import { Button } from '../../components/Button';
import { EmptyState } from '../../components/EmptyState';
import { ErrorNotice } from '../../components/ErrorNotice';
import { LoadingScreen } from '../../components/LoadingScreen';
import { Screen } from '../../components/Screen';
import { useAsyncData } from '../../hooks/useAsyncData';
import { API_BASE_URL } from '../../lib/config';
import { formatDate, formatDateTime, internshipTypeLabels, roleLabels } from '../../lib/format';
import { colors } from '../../lib/theme';
import { useAuth } from '../auth/AuthContext';
import { ActivityCard } from './ActivityCard';

type MobileTab = 'overview' | 'notifications' | 'portal' | 'forms';

export function ActivitiesScreen() {
  const { user, logout } = useAuth();
  const [tab, setTab] = useState<MobileTab>('overview');
  const [markingRead, setMarkingRead] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  const { data, loading, error, reload } = useAsyncData(async () => {
    const [portal, publicPeriods, internshipsPage, notificationsRes, forms] = await Promise.all([
      activitiesApi.portal(),
      activitiesApi.openPeriods().catch(() => []),
      participationsApi.internships(30).catch(() => ({ items: [], total: 0, page: 1, pageSize: 30 })),
      participationsApi.notifications(false, 30).catch(() => ({ items: [], unread: 0 })),
      activitiesApi.forms().catch(() => []),
    ]);

    const openPeriods = publicPeriods.filter((p) => p.status === 'Open');

    return {
      portal,
      openPeriods,
      internships: internshipsPage.items,
      totalInternships: internshipsPage.total,
      notifications: notificationsRes.items,
      unreadNotifications: notificationsRes.unread,
      forms,
    };
  }, [user?.id]);

  async function onLogout() {
    await logout();
    router.replace('/login');
  }

  async function onMarkAllRead() {
    setMarkingRead(true);
    setActionError(null);
    try {
      await participationsApi.markAllNotificationsRead();
      await reload();
    } catch (err) {
      setActionError(getErrorMessage(err));
    } finally {
      setMarkingRead(false);
    }
  }

  if (loading && !data) return <LoadingScreen label="Đang đồng bộ dữ liệu thực tập DThU..." />;

  const isStudent = user?.role === 'Student';

  return (
    <Screen refreshing={loading} onRefresh={() => void reload()}>
      <View style={styles.header}>
        <View style={styles.headerInfo}>
          <View style={styles.roleRow}>
            <Badge label={user ? roleLabels[user.role] : 'Thành viên'} tone="blue" />
            {user?.student ? (
              <Text style={styles.subIdentity}>
                {user.student.studentCode} · {user.student.credits} TC
              </Text>
            ) : user?.lecturer ? (
              <Text style={styles.subIdentity}>{user.lecturer.lecturerCode}</Text>
            ) : user?.company ? (
              <Text style={styles.subIdentity}>{user.company.name}</Text>
            ) : null}
          </View>
          <Text style={styles.name}>{user?.fullName ?? 'Người dùng DThU'}</Text>
        </View>
        <Pressable onPress={() => void onLogout()} hitSlop={8}>
          <Text style={styles.logout}>Đăng xuất</Text>
        </Pressable>
      </View>

      <Button title="📷 Quét QR xác minh chứng nhận Blockchain" onPress={() => router.push('/scan')} />

      <View style={styles.tabs}>
        {(
          [
            ['overview', `Thực tập (${data?.internships.length ?? 0})`],
            ['notifications', `Thông báo (${data?.unreadNotifications ?? 0})`],
            ['portal', 'Cổng DThU'],
            ['forms', `Biểu mẫu (${data?.forms.length ?? 0})`],
          ] as Array<[MobileTab, string]>
        ).map(([key, label]) => (
          <Pressable
            key={key}
            onPress={() => setTab(key)}
            style={[styles.tabBtn, tab === key && styles.tabBtnActive]}
          >
            <Text style={[styles.tabText, tab === key && styles.tabTextActive]}>{label}</Text>
          </Pressable>
        ))}
      </View>

      {actionError && <ErrorNotice message={actionError} />}
      {error && <ErrorNotice message={error} onRetry={() => void reload()} />}

      {tab === 'overview' && (
        <View style={styles.sectionWrap}>
          {user?.student && (
            <View style={styles.stats}>
              <View style={styles.stat}>
                <Text style={styles.statLabel}>Tín chỉ</Text>
                <Text style={styles.statValue}>{user.student.credits}</Text>
              </View>
              <View style={styles.stat}>
                <Text style={styles.statLabel}>Đạt TTCS</Text>
                <Text style={styles.statValue}>{user.student.hasPassedTtcs ? 'Đã đạt' : 'Chưa'}</Text>
              </View>
              <View style={styles.stat}>
                <Text style={styles.statLabel}>Đợt đang mở</Text>
                <Text style={styles.statValue}>{data?.openPeriods.length ?? 0}</Text>
              </View>
            </View>
          )}

          <Text style={styles.sectionTitle}>Đợt thực tập đang mở ({data?.openPeriods.length ?? 0})</Text>
          {!data || data.openPeriods.length === 0 ? (
            <EmptyState
              title="Hiện không có đợt đang mở đăng ký"
              description="Các đợt TTCS / TTTN do Phòng Đào tạo mở sẽ hiển thị tự động tại đây."
            />
          ) : (
            <View style={styles.list}>
              {data.openPeriods.map((p) => (
                <View key={p.id} style={styles.periodCard}>
                  <View style={styles.periodHeader}>
                    <Badge
                      label={p.type === 'Tttn' ? 'TTTN' : 'TTCS'}
                      tone={p.type === 'Tttn' ? 'purple' : 'blue'}
                    />
                    <Badge label="Đang mở" tone="green" />
                  </View>
                  <Text style={styles.periodTitle}>{p.name}</Text>
                  <Text style={styles.periodMeta}>{internshipTypeLabels[p.type]}</Text>
                  <Text style={styles.periodMeta}>
                    Hạn đăng ký: {formatDate(p.registerStart)} → {formatDate(p.registerEnd)}
                  </Text>
                  <Text style={styles.periodMeta}>
                    Thực tập: {formatDate(p.startDate)} → {formatDate(p.endDate)} · Hạn báo cáo: {formatDate(p.reportDeadline)}
                  </Text>
                </View>
              ))}
            </View>
          )}

          <Text style={[styles.sectionTitle, { marginTop: 14 }]}>
            {isStudent ? 'Hồ sơ & Kết quả thực tập của tôi' : 'Danh sách hồ sơ thực tập phụ trách'} (
            {data?.internships.length ?? 0})
          </Text>

          {!data || data.internships.length === 0 ? (
            <EmptyState
              title="Chưa có hồ sơ thực tập"
              description="Hồ sơ thực tập, lịch họp hướng dẫn, nhật ký tuần và điểm tổng kết sẽ hiển thị tại đây."
            />
          ) : (
            <View style={styles.list}>
              {data.internships.map((item) => (
                <ActivityCard
                  key={item.id}
                  internship={item}
                  showStudent={!isStudent}
                  onOpen={() => router.push(`/activities/${item.id}`)}
                />
              ))}
            </View>
          )}
        </View>
      )}

      {tab === 'notifications' && (
        <View style={styles.sectionWrap}>
          <View style={styles.rowBetween}>
            <Text style={styles.sectionTitle}>
              Thông báo hệ thống ({data?.unreadNotifications ?? 0} chưa đọc)
            </Text>
            {(data?.unreadNotifications ?? 0) > 0 && (
              <Button
                title="Đánh dấu đã đọc"
                variant="ghost"
                small
                loading={markingRead}
                onPress={() => void onMarkAllRead()}
              />
            )}
          </View>
          {!data || data.notifications.length === 0 ? (
            <EmptyState
              title="Chưa có thông báo mới"
              description="Thông báo duyệt đề cương, lịch họp, nhận xét nhật ký và công bố điểm sẽ gửi về đây."
            />
          ) : (
            <View style={styles.list}>
              {data.notifications.map((n) => (
                <View key={n.id} style={[styles.noticeCard, !n.isRead && styles.noticeUnread]}>
                  <View style={styles.rowBetween}>
                    <Badge label={n.type} tone={n.isRead ? 'gray' : 'blue'} />
                    <Text style={styles.timeText}>{formatDateTime(n.createdAt)}</Text>
                  </View>
                  <Text style={styles.noticeTitle}>{n.title}</Text>
                  <Text style={styles.noticeBody}>{n.message}</Text>
                </View>
              ))}
            </View>
          )}
        </View>
      )}

      {tab === 'portal' && data?.portal && (
        <View style={styles.sectionWrap}>
          <View style={styles.stats}>
            <View style={styles.stat}>
              <Text style={styles.statLabel}>DN đối tác</Text>
              <Text style={styles.statValue}>{data.portal.stats.verifiedCompanies}</Text>
            </View>
            <View style={styles.stat}>
              <Text style={styles.statLabel}>Tin tuyển mở</Text>
              <Text style={styles.statValue}>{data.portal.stats.openJobs}</Text>
            </View>
            <View style={styles.stat}>
              <Text style={styles.statLabel}>Đúng tiến độ</Text>
              <Text style={styles.statValue}>{data.portal.stats.onTrackRatePercent}%</Text>
            </View>
          </View>

          <Text style={styles.sectionTitle}>
            Tin tức &amp; Thông báo Khoa — ĐH Đồng Tháp ({data.portal.news.length})
          </Text>
          <View style={styles.list}>
            {data.portal.news.slice(0, 12).map((article) => (
              <View key={article.id} style={styles.newsCard}>
                <View style={styles.rowBetween}>
                  <Badge
                    label={article.category}
                    tone={article.category === 'Thông báo' ? 'amber' : 'blue'}
                  />
                  <Text style={styles.timeText}>{formatDate(article.publishedAt)}</Text>
                </View>
                <Text style={styles.newsTitle}>{article.title}</Text>
                <Text style={styles.newsSummary} numberOfLines={3}>
                  {article.summary}
                </Text>
                <Text style={styles.newsAuthor}>{article.authorName}</Text>
              </View>
            ))}
          </View>
        </View>
      )}

      {tab === 'forms' && (
        <View style={styles.sectionWrap}>
          <Text style={styles.sectionTitle}>Biểu mẫu thực tập hiện hành ({data?.forms.length ?? 0})</Text>
          {!data || data.forms.length === 0 ? (
            <EmptyState
              title="Chưa có biểu mẫu"
              description="Các biểu mẫu TTCS, TTTN do Khoa ban hành sẽ xuất hiện tại đây."
            />
          ) : (
            <View style={styles.list}>
              {data.forms.map((f) => (
                <View key={f.id} style={styles.periodCard}>
                  <View style={styles.rowBetween}>
                    <Badge label={f.category} tone="blue" />
                    {f.createdAt ? <Text style={styles.timeText}>{formatDate(f.createdAt)}</Text> : null}
                  </View>
                  <Text style={styles.periodTitle}>{f.title}</Text>
                  {f.description ? <Text style={styles.periodMeta}>{f.description}</Text> : null}
                  {!f.fileUrl.startsWith('/api/files/') && (
                    <Button
                      title="Mở đường dẫn biểu mẫu"
                      variant="ghost"
                      small
                      onPress={() =>
                        void Linking.openURL(
                          f.fileUrl.startsWith('http') ? f.fileUrl : `${API_BASE_URL}${f.fileUrl}`,
                        )
                      }
                    />
                  )}
                </View>
              ))}
            </View>
          )}
        </View>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 14,
    gap: 10,
  },
  headerInfo: { flex: 1, gap: 4 },
  roleRow: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: 8 },
  subIdentity: { fontSize: 12, color: colors.muted, fontWeight: '600' },
  name: { fontSize: 20, fontWeight: '800', color: colors.text },
  logout: { fontSize: 13, color: colors.red, fontWeight: '700' },
  tabs: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 6,
    marginTop: 12,
    marginBottom: 14,
  },
  tabBtn: {
    paddingHorizontal: 11,
    paddingVertical: 7,
    borderRadius: 999,
    backgroundColor: colors.surface,
    borderWidth: 1,
    borderColor: colors.border,
  },
  tabBtnActive: {
    backgroundColor: colors.primary,
    borderColor: colors.primary,
  },
  tabText: { fontSize: 12, fontWeight: '700', color: colors.muted },
  tabTextActive: { color: '#ffffff' },
  sectionWrap: { gap: 10 },
  stats: { flexDirection: 'row', gap: 8, marginBottom: 4 },
  stat: {
    flex: 1,
    backgroundColor: colors.surface,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 13,
    padding: 11,
  },
  statLabel: { fontSize: 10, fontWeight: '700', color: colors.muted, textTransform: 'uppercase' },
  statValue: { fontSize: 16, fontWeight: '800', color: colors.text, marginTop: 4 },
  sectionTitle: { fontSize: 15, fontWeight: '800', color: colors.text },
  rowBetween: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 8,
  },
  list: { gap: 10 },
  periodCard: {
    backgroundColor: colors.surface,
    borderRadius: 15,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 14,
    gap: 6,
  },
  periodHeader: { flexDirection: 'row', justifyContent: 'space-between', gap: 8 },
  periodTitle: { fontSize: 14.5, fontWeight: '800', color: colors.text },
  periodMeta: { fontSize: 12.5, color: colors.muted, lineHeight: 18 },
  noticeCard: {
    backgroundColor: colors.surface,
    borderRadius: 15,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 13,
    gap: 6,
  },
  noticeUnread: {
    borderColor: colors.primary,
    backgroundColor: colors.primarySoft,
  },
  noticeTitle: { fontSize: 14, fontWeight: '800', color: colors.text },
  noticeBody: { fontSize: 12.5, color: colors.muted, lineHeight: 18 },
  newsCard: {
    backgroundColor: colors.surface,
    borderRadius: 15,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 14,
    gap: 6,
  },
  newsTitle: { fontSize: 14.5, fontWeight: '800', color: colors.text, lineHeight: 20 },
  newsSummary: { fontSize: 12.5, color: colors.muted, lineHeight: 18 },
  newsAuthor: { fontSize: 11.5, fontWeight: '600', color: colors.primary },
  timeText: { fontSize: 11.5, color: colors.muted },
});
