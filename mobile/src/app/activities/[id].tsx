import { useLocalSearchParams } from 'expo-router';
import { ActivityDetailScreen } from '../../features/activities/ActivityDetailScreen';
import { LoadingScreen } from '../../components/LoadingScreen';

export default function ActivityDetailRoute() {
  const params = useLocalSearchParams<{ id?: string | string[] }>();
  const raw = Array.isArray(params.id) ? params.id[0] : params.id;

  if (!raw || !raw.trim()) {
    return <LoadingScreen label="Mã hồ sơ thực tập không hợp lệ" />;
  }

  return <ActivityDetailScreen internshipId={raw.trim()} />;
}
