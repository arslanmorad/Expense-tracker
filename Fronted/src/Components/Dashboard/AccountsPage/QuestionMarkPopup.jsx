import { useEffect, useRef} from "react";


export default function QuestionMarkPopup({onClose}){
    const dialogRef = useRef(null);

    useEffect(() => {
        dialogRef.current.showModal();
    }, []);

    return (
  <dialog className="question-mark-dialog" ref={dialogRef}>
    <button type="button" className="create-close-btn" onClick={onClose}>
      ✕
    </button>

    <h2>What is Account Type?</h2>
    
    <p className="qm-minimal-text">
      Choose the category that matches how you use this account—such as{" "}
      <strong>Checking</strong> for daily spending, <strong>Savings</strong> for
      setting money aside, or <strong>Cash</strong> for physical money. This helps
      keep your balances organized across your dashboard.
    </p>
  </dialog>
);


}
