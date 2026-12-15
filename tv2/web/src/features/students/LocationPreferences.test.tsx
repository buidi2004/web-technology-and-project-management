import {useState} from 'react';
import {render,screen,within} from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import {expect,it} from 'vitest';
import type {Catalogs,PreferredLocation} from '../../shared/api/types';
import {LocationPreferences} from './LocationPreferences';
const catalogs:Catalogs={majors:[],skills:[],provinces:[{code:'HN',label:'Hà Nội'},{code:'DT',label:'Đồng Tháp'}],cities:[{code:'DT_CAO_LANH',label:'Cao Lãnh',provinceCode:'DT'},{code:'DT_SA_DEC',label:'Sa Đéc',provinceCode:'DT'},{code:'HN_SON_TAY',label:'Sơn Tây',provinceCode:'HN'}]};
function Harness(){const [value,setValue]=useState<PreferredLocation[]>([]);return <><LocationPreferences catalogs={catalogs} value={value} onChange={setValue}/><output data-testid="value">{JSON.stringify(value)}</output></>;}
it('requires province first, filters children, resets stale city and stores both levels',async()=>{
 render(<Harness/>);const user=userEvent.setup();const province=screen.getByLabelText('Tỉnh/thành phố');const city=screen.getByLabelText('Thành phố/khu vực');
 expect(city).toBeDisabled();expect(screen.getByRole('button',{name:'Thêm địa điểm'})).toBeDisabled();
 await user.selectOptions(province,'DT');expect(city).toBeEnabled();expect(within(city).queryByRole('option',{name:'Sơn Tây'})).not.toBeInTheDocument();
 await user.selectOptions(city,'DT_CAO_LANH');await user.click(screen.getByRole('button',{name:'Thêm địa điểm'}));
 expect(JSON.parse(screen.getByTestId('value').textContent!)).toEqual([{provinceCode:'DT',cityCodes:['DT_CAO_LANH']}]);
 await user.selectOptions(province,'HN');expect(city).toHaveValue('');expect(within(city).queryByRole('option',{name:'Cao Lãnh'})).not.toBeInTheDocument();
 await user.click(screen.getByRole('button',{name:'Thêm địa điểm'}));expect(screen.getByText('Toàn Hà Nội')).toBeVisible();
});
it('deduplicates cities, lets whole-province replace them and removes the last selection',async()=>{
 render(<Harness/>);const user=userEvent.setup();await user.selectOptions(screen.getByLabelText('Tỉnh/thành phố'),'DT');
 const city=screen.getByLabelText('Thành phố/khu vực');const add=screen.getByRole('button',{name:'Thêm địa điểm'});
 await user.selectOptions(city,'DT_CAO_LANH');await user.click(add);await user.click(add);
 await user.selectOptions(city,'DT_SA_DEC');await user.click(add);expect(screen.getAllByRole('button',{name:/Bỏ địa điểm/})).toHaveLength(2);
 await user.click(screen.getByRole('button',{name:'Bỏ địa điểm Cao Lãnh · Đồng Tháp'}));expect(screen.getByTestId('value')).toHaveTextContent('DT_SA_DEC');
 await user.selectOptions(city,'');await user.click(add);expect(JSON.parse(screen.getByTestId('value').textContent!)).toEqual([{provinceCode:'DT',cityCodes:[]}]);
 await user.click(screen.getByRole('button',{name:'Bỏ địa điểm Toàn Đồng Tháp'}));expect(screen.getByTestId('value')).toHaveTextContent('[]');
});
