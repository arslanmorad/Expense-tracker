import { useEffect, useRef, useState } from "react";
import { API_ENDPOINTS } from "../../../Configration/Urls";
import Nofications from "./Nofications";


export default function UnreadAllNoficationPopup({onClose}){
    const dialogRef = useRef(null);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState(null);

    useEffect(() => {
        dialogRef.current.showModal();

    }, [])

    const handleUnreadAllNotifications = async (e) => {
        const token = localStorage.getItem("token");
        if (!token){
            setLoading(false);
            setError("User must be logged in");
            return;
        }

        setLoading(true);
        setError(null);



        try{
            const response = await fetch(API_ENDPOINTS.markAllAsUnreadNofication,{
                method: "PUT",
                headers: {
                    "Authorization": "Bearer " + token,
                },

            });

            if (!response.ok){
                
                setError("Failed to unread all nofication"); 
                throw new Error("Failed to unread all nofication");
            }

            

            onClose();


        } catch(error){
            setError("Error unreading all nofication: ", error);
            

        } finally{
            setLoading(false);
        }

    }

    return(
    <dialog ref={dialogRef}>
        <p className="dialog-text">Are you sure you want to mark all as unread?</p>
      <button className="dialog-btn-yes-unread" onClick={() => handleUnreadAllNotifications()}>Yes</button>
      <button className="dialog-btn-no" onClick={() => onClose()}>✕</button>
    </dialog>
  );
    
}