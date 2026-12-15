import {useState} from 'react';
import {MapPin,Plus,X} from 'lucide-react';
import type {Catalogs,PreferredLocation} from '../../shared/api/types';
import {Button,FormField,Select} from '../../shared/components/ui';
import './locations.css';

const featuredCodes=new Set(['HN','HCM','DN','HP','CT','HUE','BN','DNI','DT','KH']);
export function LocationPreferences({catalogs,value,onChange}:{catalogs:Catalogs;value:PreferredLocation[];onChange:(value:PreferredLocation[])=>void}) {
 const [province,setProvince]=useState('');const [city,setCity]=useState('');
 const cities=(catalogs.cities??[]).filter(item=>item.provinceCode===province);
 function add() {
  if(!province)return;
  const existing=value.find(item=>item.provinceCode===province);
  const cityCodes=city?[...new Set([...(existing?.cityCodes??[]),city])]:[];
  onChange([...value.filter(item=>item.provinceCode!==province),{provinceCode:province,cityCodes}].sort((a,b)=>a.provinceCode.localeCompare(b.provinceCode)));
 }
 function remove(provinceCode:string,cityCode?:string) {
  onChange(value.flatMap(item=>{
   if(item.provinceCode!==provinceCode)return [item];
   const remaining=item.cityCodes.filter(code=>code!==cityCode);
   return cityCode&&remaining.length?[{...item,cityCodes:remaining}]:[];
  }));
 }
 return <div className="location-preferences">
  <div className="location-heading"><MapPin size={16}/><span className="field-label">Địa điểm ưu tiên</span><span className="location-count">{value.length} tỉnh/thành</span></div>
  <div className="location-controls">
   <FormField id="preferred-province" label="Tỉnh/thành phố">{props=><Select {...props} value={province} onChange={event=>{setProvince(event.target.value);setCity('');}}><option value="">Chọn tỉnh/thành phố</option><optgroup label="Gợi ý cho ngành IT">{catalogs.provinces.filter(item=>featuredCodes.has(item.code)).map(item=><option key={item.code} value={item.code}>{item.label}</option>)}</optgroup><optgroup label="Các tỉnh/thành phố khác">{catalogs.provinces.filter(item=>!featuredCodes.has(item.code)).map(item=><option key={item.code} value={item.code}>{item.label}</option>)}</optgroup></Select>}</FormField>
   <FormField id="preferred-city" label="Thành phố/khu vực" hint={province?'Có thể chọn cả tỉnh/thành phố.':'Chọn tỉnh/thành phố trước.'}>{props=><Select {...props} disabled={!province} value={city} onChange={event=>setCity(event.target.value)}><option value="">{province?'Toàn tỉnh/thành phố':'Chọn tỉnh trước'}</option>{cities.map(item=><option key={item.code} value={item.code}>{item.label}</option>)}</Select>}</FormField>
   <Button type="button" variant="secondary" disabled={!province} onClick={add}><Plus size={16}/>Thêm địa điểm</Button>
  </div>
  <small className="field-hint">Chọn tỉnh, chọn khu vực nếu cần, rồi nhấn Thêm địa điểm. Không chọn nghĩa là bạn sẵn sàng với mọi địa điểm.</small>
  {!!value.length&&<ul className="selected-locations" aria-label="Địa điểm đã chọn">{value.flatMap(item=>{
   const provinceLabel=catalogs.provinces.find(p=>p.code===item.provinceCode)?.label??item.provinceCode;
   return (item.cityCodes.length?item.cityCodes:[null]).map(code=>{
    const label=code?`${(catalogs.cities??[]).find(c=>c.code===code)?.label??code} · ${provinceLabel}`:`Toàn ${provinceLabel}`;
    return <li key={`${item.provinceCode}-${code??'all'}`}><MapPin size={13}/><span>{label}</span><button type="button" aria-label={`Bỏ địa điểm ${label}`} onClick={()=>remove(item.provinceCode,code??undefined)}><X size={14}/></button></li>;
   });
  })}</ul>}
  <small className="field-hint location-geography-note">Danh mục gồm 34 tỉnh/thành; khu vực dùng tên đô thị quen thuộc, có thể là tên thành phố trước sắp xếp.</small>
 </div>;
}
