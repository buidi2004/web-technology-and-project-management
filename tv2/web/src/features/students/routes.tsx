import type {RouteObject} from 'react-router-dom';
import {ProfilePage} from './ProfilePage';
import {CvsPage} from './CvsPage';
export const studentRoutes:RouteObject[]=[
 {path:'/student/profile',element:<ProfilePage/>},
 {path:'/student/cvs',element:<CvsPage/>},
];
