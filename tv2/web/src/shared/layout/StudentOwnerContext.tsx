import {createContext,useContext,type ReactNode} from 'react';

const StudentOwnerContext=createContext<string|null>(null);
// Supply the authenticated M1 user ID. Never derive this from form fields or JWT parsing.
export function StudentOwnerProvider({userId,children}:{userId:string;children:ReactNode}) {
 return <StudentOwnerContext.Provider value={userId}>{children}</StudentOwnerContext.Provider>;
}
export function useStudentOwner(){return useContext(StudentOwnerContext);}
