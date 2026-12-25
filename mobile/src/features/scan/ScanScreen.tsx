import * as Linking from 'expo-linking';
import { router, useLocalSearchParams } from 'expo-router';
import { CameraView, useCameraPermissions, type BarcodeScanningResult } from 'expo-camera';
import { useEffect, useRef, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { activitiesApi } from '../../api/activities';
import { getErrorMessage } from '../../api/client';
import type { VerificationOutcome, VerifyResultDto } from '../../api/types';
import { Badge } from '../../components/Badge';
import { Button } from '../../components/Button';
import { ErrorNotice } from '../../components/ErrorNotice';
import { FormField } from '../../components/FormField';
import { Screen } from '../../components/Screen';
import { formatDate, verificationOutcomeLabels } from '../../lib/format';
import { parseCertificateQr } from '../../lib/qr';
import { colors } from '../../lib/theme';

const outcomeTone: Record<VerificationOutcome, 'green' | 'red' | 'amber' | 'gray'> = {
  Valid: 'green',
  Revoked: 'red',
  Mismatch: 'amber',
  NotFound: 'gray',
};

export function ScanScreen() {
  const params = useLocalSearchParams<{ code?: string | string[] }>();
  const initialCode = Array.isArray(params.code) ? params.code[0] : params.code;

  const [permission, requestPermission] = useCameraPermissions();
  const [manualRecord, setManualRecord] = useState(initialCode ?? '');
  const [manualHash, setManualHash] = useState('');
  const [busy, setBusy] = useState(false);
  const [result, setResult] = useState<VerifyResultDto | null>(null);
  const [error, setError] = useState<string | null>(null);
  const locked = useRef(false);
  const autoVerifiedRef = useRef(false);

  async function verifyPayload(rawRecord: string, rawHash?: string) {
    if (locked.current) return;

    const parsed = parseCertificateQr(rawRecord);
    if (!parsed) {
      setError('Mã QR / mã chứng nhận không hợp lệ. Cần mã định danh 64 ký tự hex hoặc URL /verify?recordId=...');
      return;
    }

    const effectiveHash = rawHash?.trim()
      ? rawHash.trim().replace(/^0x/i, '').toLowerCase()
      : parsed.dataHash;

    if (effectiveHash && !/^[0-9a-f]{64}$/i.test(effectiveHash)) {
      setError('Mã băm SHA-256 đối chiếu phải gồm đúng 64 ký tự hex.');
      return;
    }

    locked.current = true;
    setBusy(true);
    setError(null);

    try {
      const verifyRes = effectiveHash
        ? await activitiesApi.verifyHash(parsed.recordId, effectiveHash)
        : await activitiesApi.verifyRecord(parsed.recordId);
      setManualRecord(parsed.recordId);
      if (effectiveHash) setManualHash(effectiveHash);
      setResult(verifyRes);
    } catch (err) {
      setResult(null);
      setError(getErrorMessage(err));
    } finally {
      setBusy(false);
      setTimeout(() => {
        locked.current = false;
      }, 900);
    }
  }

  useEffect(() => {
    if (autoVerifiedRef.current || !initialCode) return;
    autoVerifiedRef.current = true;
    void verifyPayload(initialCode);
  }, [initialCode]);

  function onScanned(scanResult: BarcodeScanningResult) {
    void verifyPayload(scanResult.data);
  }

  return (
    <Screen>
      <Pressable
        onPress={() => (router.canGoBack() ? router.back() : router.replace('/'))}
        hitSlop={8}
      >
        <Text style={styles.back}>← Quay lại</Text>
      </Pressable>

      <Text style={styles.title}>Xác minh chứng nhận QR</Text>
      <Text style={styles.subtitle}>
        Quét mã QR trên chứng nhận thực tập DThU hoặc nhập mã chứng nhận 64 ký tự hex để đối chiếu trực tiếp với hợp đồng thông minh Polygon Amoy (ChainId 80002).
      </Text>

      {error && <ErrorNotice message={error} />}

      <View style={styles.cameraBox}>
        {!permission ? (
          <View style={styles.placeholder}>
            <Text style={styles.placeholderText}>Đang kiểm tra quyền camera...</Text>
          </View>
        ) : !permission.granted ? (
          <View style={styles.placeholder}>
            <Text style={styles.placeholderText}>
              Cấp quyền camera để quét trực tiếp mã QR in trên chứng nhận thực tập.
            </Text>
            <Button title="Cấp quyền camera" onPress={() => void requestPermission()} small />
          </View>
        ) : (
          <CameraView
            style={styles.camera}
            facing="back"
            barcodeScannerSettings={{ barcodeTypes: ['qr'] }}
            onBarcodeScanned={busy ? undefined : onScanned}
          />
        )}
        <View pointerEvents="none" style={styles.frame} />
      </View>

      {result && (
        <View style={styles.resultCard}>
          <View style={styles.resultHeader}>
            <Badge
              label={verificationOutcomeLabels[result.outcome] ?? result.outcome}
              tone={outcomeTone[result.outcome] ?? 'gray'}
            />
            <Text style={styles.chainTag}>ChainId {result.chainId}</Text>
          </View>
          <Text style={styles.resultMsg}>{result.message}</Text>

          {result.studentName && (
            <View style={styles.metaList}>
              <Text style={styles.metaItem}>
                <Text style={styles.metaLabel}>Sinh viên: </Text>
                {result.studentName}
              </Text>
              <Text style={styles.metaItem}>
                <Text style={styles.metaLabel}>Đơn vị tiếp nhận: </Text>
                {result.companyName ?? '—'}
              </Text>
              <Text style={styles.metaItem}>
                <Text style={styles.metaLabel}>Đợt thực tập: </Text>
                {result.periodName ?? '—'}
              </Text>
              <Text style={styles.metaItem}>
                <Text style={styles.metaLabel}>Ngày cấp: </Text>
                {formatDate(result.issuedAt)}
              </Text>
            </View>
          )}

          {result.revokeReason ? (
            <Text style={styles.revokeNote}>Lý do thu hồi: {result.revokeReason}</Text>
          ) : null}

          <Text style={styles.mono}>RecordId: {result.recordIdHex}</Text>
          {result.dataHashHex ? <Text style={styles.mono}>SHA-256: {result.dataHashHex}</Text> : null}
          {result.contractAddress ? (
            <Text style={styles.mono}>Contract: {result.contractAddress}</Text>
          ) : null}

          {result.txHash && result.chainId === 80002 ? (
            <Button
              title="Mở giao dịch trên PolygonScan Amoy"
              variant="ghost"
              small
              onPress={() => void Linking.openURL(`https://amoy.polygonscan.com/tx/${result.txHash}`)}
            />
          ) : null}
        </View>
      )}

      <View style={styles.card}>
        <Text style={styles.sectionTitle}>Tra cứu &amp; đối chiếu thủ công</Text>
        <Text style={styles.hint}>
          Dán URL QR (/verify?recordId=...) hoặc mã chứng nhận. Tùy chọn nhập thêm mã băm SHA-256 của tệp gốc để kiểm chứng toàn vẹn nội dung qua POST /api/public/verify.
        </Text>
        <FormField
          label="Mã chứng nhận (RecordId / URL QR)"
          value={manualRecord}
          onChangeText={setManualRecord}
          placeholder="0x... hoặc https://.../verify?recordId=..."
          autoCapitalize="none"
          autoCorrect={false}
        />
        <FormField
          label="Mã băm SHA-256 tệp chứng nhận (tùy chọn)"
          value={manualHash}
          onChangeText={setManualHash}
          placeholder="Để trống nếu chỉ tra cứu trạng thái on-chain"
          autoCapitalize="none"
          autoCorrect={false}
        />
        <Button
          title="Xác minh trên Blockchain"
          onPress={() => void verifyPayload(manualRecord, manualHash)}
          loading={busy}
          disabled={!manualRecord.trim()}
        />
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  back: { fontSize: 14, fontWeight: '700', color: colors.muted, marginBottom: 10 },
  title: { fontSize: 23, fontWeight: '800', color: colors.text },
  subtitle: { fontSize: 12.5, color: colors.muted, lineHeight: 18, marginTop: 6, marginBottom: 14 },
  cameraBox: {
    height: 250,
    borderRadius: 18,
    overflow: 'hidden',
    backgroundColor: '#0f172a',
    marginBottom: 14,
    justifyContent: 'center',
  },
  camera: { flex: 1 },
  placeholder: { alignItems: 'center', justifyContent: 'center', gap: 12, padding: 24 },
  placeholderText: { color: '#e2e8f0', fontSize: 13, textAlign: 'center', lineHeight: 19 },
  frame: {
    position: 'absolute',
    alignSelf: 'center',
    width: 180,
    height: 180,
    borderRadius: 16,
    borderWidth: 3,
    borderColor: '#93c5fd',
  },
  resultCard: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 15,
    gap: 8,
    marginBottom: 14,
  },
  resultHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 8,
  },
  chainTag: { fontSize: 11, fontWeight: '700', color: colors.primary },
  resultMsg: { fontSize: 13.5, fontWeight: '700', color: colors.text, lineHeight: 19 },
  metaList: { gap: 4, paddingVertical: 4 },
  metaItem: { fontSize: 13, color: colors.text },
  metaLabel: { fontWeight: '700', color: colors.muted },
  revokeNote: { fontSize: 12.5, fontWeight: '700', color: colors.red },
  mono: { fontSize: 11, color: colors.muted },
  card: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 15,
    gap: 10,
  },
  sectionTitle: { fontSize: 15, fontWeight: '800', color: colors.text },
  hint: { fontSize: 12, color: colors.muted, lineHeight: 18 },
});
