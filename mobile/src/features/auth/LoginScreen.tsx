import { router } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { getErrorMessage } from '../../api/client';
import { Button } from '../../components/Button';
import { ErrorNotice } from '../../components/ErrorNotice';
import { FormField } from '../../components/FormField';
import { Screen } from '../../components/Screen';
import { API_BASE_URL } from '../../lib/config';
import { colors } from '../../lib/theme';
import { useAuth } from './AuthContext';

const demoAccounts = [
  { identifier: 'sv001', password: 'Sv@12345', label: 'Sinh viên' },
  { identifier: 'gv001', password: 'Gv@12345', label: 'Giảng viên' },
  { identifier: 'hr@fpt-demo.vn', password: 'Hr@12345', label: 'Doanh nghiệp' },
  { identifier: 'admin', password: 'Admin@123', label: 'Giáo vụ' },
];

export function LoginScreen() {
  const { login } = useAuth();
  const [identifier, setIdentifier] = useState('sv001');
  const [password, setPassword] = useState('Sv@12345');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit() {
    if (!identifier.trim() || !password) {
      setError('Vui lòng nhập tài khoản / email và mật khẩu');
      return;
    }

    setError(null);
    setBusy(true);

    try {
      await login(identifier.trim(), password);
      router.replace('/');
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  return (
    <Screen>
      <View style={styles.hero}>
        <View style={styles.logo}>
          <Text style={styles.logoText}>DThU</Text>
        </View>
        <Text style={styles.brand}>THỰC TẬP SỐ DThU</Text>
        <Text style={styles.subtitle}>
          Cổng Quản lý Thực tập công sở, Thực tập tốt nghiệp &amp; Xác minh Chứng nhận Blockchain — Trường Đại học Đồng Tháp.
        </Text>
      </View>

      <View style={styles.card}>
        <Text style={styles.title}>Đăng nhập hệ thống</Text>

        {error && <ErrorNotice message={error} />}

        <FormField
          label="Tài khoản hoặc Email"
          value={identifier}
          onChangeText={setIdentifier}
          autoCapitalize="none"
          autoCorrect={false}
          placeholder="sv001 / gv001 / admin@dthu.edu.vn"
        />
        <FormField
          label="Mật khẩu"
          value={password}
          onChangeText={setPassword}
          secureTextEntry
          placeholder="••••••••"
        />

        <Button title="Đăng nhập" onPress={() => void submit()} loading={busy} />

        <Button
          title="📷 Quét QR xác minh chứng nhận (Công khai)"
          variant="ghost"
          onPress={() => router.push('/scan')}
        />

        <View style={styles.demo}>
          <Text style={styles.demoLabel}>Tài khoản demo 4 vai trò</Text>
          <View style={styles.chipRow}>
            {demoAccounts.map((account) => (
              <Pressable
                key={account.identifier}
                onPress={() => {
                  setIdentifier(account.identifier);
                  setPassword(account.password);
                  setError(null);
                }}
                style={styles.chip}
              >
                <Text style={styles.chipText}>{account.label}</Text>
              </Pressable>
            ))}
          </View>
        </View>

        <Pressable onPress={() => router.push('/register')} hitSlop={8}>
          <Text style={styles.link}>Doanh nghiệp đối tác mới? Gửi hồ sơ đăng ký</Text>
        </Pressable>

        <Text style={styles.apiNote}>API máy chủ: {API_BASE_URL}</Text>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  hero: { alignItems: 'center', gap: 8, marginTop: 26, marginBottom: 20 },
  logo: {
    paddingHorizontal: 14,
    height: 54,
    borderRadius: 16,
    backgroundColor: colors.primary,
    alignItems: 'center',
    justifyContent: 'center',
  },
  logoText: { color: '#fff', fontSize: 20, fontWeight: '800', letterSpacing: 1 },
  brand: { fontSize: 21, fontWeight: '800', letterSpacing: 1, color: colors.text },
  subtitle: {
    fontSize: 12.5,
    color: colors.muted,
    textAlign: 'center',
    lineHeight: 18,
    maxWidth: 330,
  },
  card: {
    backgroundColor: colors.surface,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 18,
    gap: 13,
  },
  title: { fontSize: 18, fontWeight: '800', color: colors.text },
  demo: {
    borderTopWidth: 1,
    borderTopColor: colors.border,
    paddingTop: 12,
    gap: 8,
  },
  demoLabel: {
    fontSize: 11,
    fontWeight: '700',
    color: colors.muted,
    textTransform: 'uppercase',
  },
  chipRow: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  chip: {
    backgroundColor: colors.primarySoft,
    borderRadius: 999,
    paddingHorizontal: 12,
    paddingVertical: 6,
  },
  chipText: { fontSize: 12, fontWeight: '700', color: colors.primary },
  link: { textAlign: 'center', color: colors.primary, fontWeight: '600', fontSize: 13 },
  apiNote: { textAlign: 'center', color: colors.muted, fontSize: 11 },
});
