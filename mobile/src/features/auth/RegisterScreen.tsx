import { router } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { getErrorMessage } from '../../api/client';
import { Button } from '../../components/Button';
import { ErrorNotice } from '../../components/ErrorNotice';
import { FormField } from '../../components/FormField';
import { Screen } from '../../components/Screen';
import { colors } from '../../lib/theme';
import { useAuth } from './AuthContext';

export function RegisterScreen() {
  const { registerCompany } = useAuth();
  const [name, setName] = useState('');
  const [taxCode, setTaxCode] = useState('');
  const [address, setAddress] = useState('');
  const [representativeName, setRepresentativeName] = useState('');
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [contactPhone, setContactPhone] = useState('');
  const [proofDocumentUrl, setProofDocumentUrl] = useState('');
  const [password, setPassword] = useState('');
  const [notice, setNotice] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit() {
    setError(null);
    setNotice(null);

    if (!/^\d{10}(\d{3})?$/.test(taxCode.trim())) {
      setError('Mã số thuế phải gồm 10 hoặc 13 chữ số');
      return;
    }
    if (password.length < 8) {
      setError('Mật khẩu tối thiểu 8 ký tự');
      return;
    }
    const proofUrl = proofDocumentUrl.trim();
    if (!/^\/api\/files\/[0-9a-f-]{36}$/i.test(proofUrl)) {
      setError(
        'Vui lòng đính kèm giấy phép ĐKKD trên cổng web (/dang-ky-doanh-nghiep) hoặc nhập mã tệp hợp lệ dạng /api/files/{id}.',
      );
      return;
    }

    setBusy(true);
    try {
      const msg = await registerCompany({
        name: name.trim(),
        taxCode: taxCode.trim(),
        address: address.trim(),
        representativeName: representativeName.trim(),
        fullName: fullName.trim() || representativeName.trim(),
        email: email.trim(),
        contactEmail: email.trim(),
        contactPhone: contactPhone.trim() || undefined,
        industry: 'Công nghệ thông tin',
        proofDocumentUrl: proofUrl,
        password,
      });
      setNotice(msg || 'Đã gửi đăng ký doanh nghiệp, chờ Giáo vụ Khoa xác thực.');
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  return (
    <Screen>
      <View style={styles.header}>
        <Text style={styles.title}>Đăng ký đối tác doanh nghiệp</Text>
        <Text style={styles.subtitle}>
          Gửi hồ sơ pháp lý để Giáo vụ Trường Đại học Đồng Tháp xác minh và cấp quyền đăng tin tuyển thực tập sinh.
        </Text>
      </View>

      <View style={styles.card}>
        <Text style={styles.note}>
          Lưu ý: Hồ sơ đăng ký bắt buộc có giấy phép ĐKKD (PDF/JPG/PNG ≤ 5 MB). Ứng dụng di động chưa tích hợp bộ chọn tệp — khuyến nghị tải giấy phép và nộp hồ sơ trực tiếp tại trang web /dang-ky-doanh-nghiep, hoặc dán đường dẫn tệp đã tải lên ({'/api/files/{id}'}) bên dưới.
        </Text>
        {notice && <ErrorNotice message={notice} tone="success" />}
        {error && <ErrorNotice message={error} />}

        <FormField
          label="Tên doanh nghiệp"
          value={name}
          onChangeText={setName}
          placeholder="Công ty TNHH Công nghệ..."
        />
        <FormField
          label="Mã số thuế (10 hoặc 13 số)"
          value={taxCode}
          onChangeText={setTaxCode}
          keyboardType="numeric"
          placeholder="0312345678"
        />
        <FormField
          label="Địa chỉ trụ sở"
          value={address}
          onChangeText={setAddress}
          placeholder="Số nhà, đường, tỉnh/thành phố"
        />
        <FormField
          label="Người đại diện pháp luật"
          value={representativeName}
          onChangeText={setRepresentativeName}
          placeholder="Nguyễn Văn A"
        />
        <FormField
          label="Người phụ trách tuyển dụng"
          value={fullName}
          onChangeText={setFullName}
          placeholder="Trần Thị B"
        />
        <FormField
          label="Email tài khoản đăng nhập"
          value={email}
          onChangeText={setEmail}
          autoCapitalize="none"
          keyboardType="email-address"
          placeholder="hr@company.vn"
        />
        <FormField
          label="Số điện thoại liên hệ"
          value={contactPhone}
          onChangeText={setContactPhone}
          keyboardType="phone-pad"
          placeholder="0909123456"
        />
        <FormField
          label="Đường dẫn giấy phép ĐKKD (/api/files/{id})"
          value={proofDocumentUrl}
          onChangeText={setProofDocumentUrl}
          autoCapitalize="none"
          autoCorrect={false}
          placeholder="/api/files/00000000-0000-0000-0000-000000000000"
        />
        <FormField
          label="Mật khẩu (tối thiểu 8 ký tự)"
          value={password}
          onChangeText={setPassword}
          secureTextEntry
          placeholder="••••••••"
        />

        <Button title="Gửi hồ sơ đăng ký" onPress={() => void submit()} loading={busy} />

        <Pressable onPress={() => router.replace('/login')} hitSlop={8}>
          <Text style={styles.link}>Quay lại màn hình đăng nhập</Text>
        </Pressable>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: { gap: 4, marginTop: 16, marginBottom: 14 },
  title: { fontSize: 22, fontWeight: '800', color: colors.text },
  subtitle: { fontSize: 12.5, color: colors.muted, lineHeight: 18 },
  card: {
    backgroundColor: colors.surface,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 16,
    gap: 12,
  },
  link: { textAlign: 'center', color: colors.primary, fontWeight: '600', fontSize: 13 },
  note: {
    fontSize: 12,
    lineHeight: 17,
    color: colors.primaryDark,
    backgroundColor: colors.primarySoft,
    padding: 10,
    borderRadius: 10,
  },
});
