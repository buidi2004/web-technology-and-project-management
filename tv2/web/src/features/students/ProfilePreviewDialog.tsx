import {BriefcaseBusiness,Check,FileText,GraduationCap,MapPin,ShieldCheck,Sparkles,UserRound} from 'lucide-react';
import type {Catalogs,CvRef,ProfileInput} from '../../shared/api/types';
import {Button,Modal} from '../../shared/components/ui';
import './profile-enhancements.css';

const workModes={ONSITE:'Tại văn phòng',HYBRID:'Kết hợp',REMOTE:'Từ xa'};
const displayDate=(value:string|null)=>{if(!value)return 'Chưa bổ sung';const date=new Date(value+'T00:00:00+07:00');return Number.isNaN(date.getTime())?'Chưa bổ sung':new Intl.DateTimeFormat('vi-VN',{timeZone:'Asia/Bangkok'}).format(date);};
export function ProfilePreviewDialog({input,studentCode,catalogs,defaultCv,dirty,onClose}:{input:ProfileInput;studentCode:string;catalogs:Catalogs;defaultCv?:CvRef;dirty:boolean;onClose:()=>void}) {
 const locations=input.preferredLocations??input.preferredProvinceCodes.map(provinceCode=>({provinceCode,cityCodes:[]}));
 const initials=input.fullName.trim().split(/\s+/).slice(-2).map(part=>part[0]).join('');
 return <Modal title="Xem trước hồ sơ" onClose={onClose} className="profile-preview-dialog">
  <div className="preview-state"><ShieldCheck size={15}/>{dirty?'Bản xem trước có thay đổi chưa lưu lên hệ thống':'Bản xem trước hồ sơ đã lưu'}<span>Chỉ bạn xem được</span></div>
  <article className="profile-preview-sheet" aria-label="Bản tóm tắt hồ sơ">
   <header className="preview-cover"><div className="preview-avatar">{initials||<UserRound size={30}/>}</div><div><span className="preview-kicker">HỒ SƠ SINH VIÊN</span><h3>{input.fullName.trim()||'Chưa bổ sung họ tên'}</h3><p><GraduationCap size={16}/>{catalogs.majors.find(item=>item.code===input.majorCode)?.label||'Chưa chọn chuyên ngành'}</p><div className="preview-identity"><span>{studentCode||'Chưa có mã sinh viên'}</span><span>{input.yearOfStudy===0?(input.yearOfStudyOther?.trim()||'Năm học khác'):`Sinh viên năm ${input.yearOfStudy}`}</span></div></div></header>
   <section className="preview-section"><h3><UserRound size={17}/>Giới thiệu bản thân</h3><p className="preview-bio">{input.bio.trim()||'Bạn chưa bổ sung phần giới thiệu.'}</p></section>
   <section className="preview-section"><h3><Sparkles size={17}/>Kỹ năng nổi bật</h3>{input.skillCodes.length?<ul className="preview-skills">{input.skillCodes.map(code=><li key={code}><Check size={12}/>{catalogs.skills.find(item=>item.code===code)?.label||code}</li>)}</ul>:<p className="muted">Chưa bổ sung kỹ năng.</p>}</section>
   <section className="preview-section"><h3><MapPin size={17}/>Nguyện vọng thực tập</h3><dl className="preview-preferences"><div><dt>Địa điểm</dt><dd>{locations.length?locations.map(location=>{const province=catalogs.provinces.find(item=>item.code===location.provinceCode)?.label||location.provinceCode;return <span key={location.provinceCode}>{location.cityCodes.length?location.cityCodes.map(code=>catalogs.cities?.find(item=>item.code===code)?.label||code).join(', ')+' · '+province:'Toàn '+province}</span>;}):'Sẵn sàng với mọi địa điểm'}</dd></div><div><dt>Hình thức</dt><dd>{input.preferredWorkModes.map(mode=>workModes[mode]).join(', ')||'Chưa chọn ưu tiên'}</dd></div><div><dt>Có thể bắt đầu</dt><dd>{displayDate(input.preferredStartDate)}</dd></div><div><dt>Thời lượng tối đa</dt><dd>{input.preferredDurationWeeks?`${input.preferredDurationWeeks} tuần`:'Chưa chọn ưu tiên'}</dd></div></dl></section>
   <section className="preview-section preview-cv"><FileText size={21}/><div><h3>CV mặc định</h3><p className="break-word">{defaultCv?.originalFilename||'Chưa chọn CV mặc định'}</p></div><BriefcaseBusiness size={20}/></section>
  </article><p className="preview-disclaimer">Tên hiển thị và ghi chú riêng của CV không xuất hiện trong bản tóm tắt này.</p>
  <div className="dialog-actions"><Button type="button" variant="secondary" onClick={onClose}>Tiếp tục chỉnh sửa</Button></div>
 </Modal>;
}
