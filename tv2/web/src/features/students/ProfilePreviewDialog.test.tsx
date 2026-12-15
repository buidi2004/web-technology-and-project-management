import {render,screen,within} from '@testing-library/react';
import {expect,it,vi} from 'vitest';
import {ProfilePreviewDialog} from './ProfilePreviewDialog';
import type {Catalogs,ProfileInput} from '../../shared/api/types';
const input:ProfileInput={fullName:'Nguyễn An',majorCode:'IT',yearOfStudy:0,yearOfStudyOther:'Năm 5',bio:'Dự án React\nMong muốn học hỏi',skillCodes:['REACT'],preferredProvinceCodes:['DT'],preferredLocations:[{provinceCode:'DT',cityCodes:['DT_CAO_LANH']}],preferredWorkModes:['HYBRID'],preferredStartDate:'2027-01-01',preferredDurationWeeks:12,expectedVersion:1};
const catalogs:Catalogs={majors:[{code:'IT',label:'Công nghệ thông tin'}],skills:[{code:'REACT',label:'React'}],provinces:[{code:'DT',label:'Đồng Tháp'}],cities:[{code:'DT_CAO_LANH',label:'Cao Lãnh',provinceCode:'DT'}]};
it('shows current edits and catalog labels but never renders CV private notes or labels',()=>{
 const cv={cvId:'a',studentUserId:'owner',originalFilename:'original.pdf',sizeBytes:1,createdAt:'2026-12-12T00:00:00Z',archivedAt:null,displayName:'INTERNAL LABEL',privateNote:'SECRET NOTE'};
 render(<ProfilePreviewDialog input={input} studentCode="SV001" catalogs={catalogs} defaultCv={cv} dirty onClose={vi.fn()}/>);
 const sheet=within(screen.getByRole('article',{name:'Bản tóm tắt hồ sơ'}));expect(sheet.getByText('Nguyễn An')).toBeVisible();expect(sheet.getByText('Năm 5')).toBeVisible();expect(sheet.getByText('Cao Lãnh · Đồng Tháp')).toBeVisible();expect(sheet.getByText('React')).toBeVisible();expect(sheet.getByText('original.pdf')).toBeVisible();expect(screen.queryByText('SECRET NOTE')).not.toBeInTheDocument();expect(screen.queryByText('INTERNAL LABEL')).not.toBeInTheDocument();expect(screen.getByText(/có thay đổi chưa lưu/)).toBeVisible();
});
it('handles unfinished optional fields and invalid preview dates without an API request',()=>{
 render(<ProfilePreviewDialog input={{...input,fullName:'',yearOfStudyOther:null,bio:'',skillCodes:[],preferredProvinceCodes:[],preferredLocations:[],preferredStartDate:'bad'}} studentCode="" catalogs={catalogs} dirty={false} onClose={vi.fn()}/>);
 expect(screen.getByText('Chưa bổ sung họ tên')).toBeVisible();expect(screen.getByText('Năm học khác')).toBeVisible();expect(screen.getByText('Sẵn sàng với mọi địa điểm')).toBeVisible();expect(screen.getByText('Chưa chọn CV mặc định')).toBeVisible();
});
