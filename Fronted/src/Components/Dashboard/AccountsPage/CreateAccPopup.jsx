import { useEffect, useRef, useState } from "react";
import { API_ENDPOINTS } from "../../../Configration/Urls";
import "/src/Css/Dashboard/AccountPage/CreateAccPopup.css";
import QuestionMarkPopup from "./QuestionMarkPopup";

export default function CreateAccPopup({onClose}) {
  const dialogRef = useRef(null);
  const [name, setName] = useState("");
  const [type, setType] = useState("Checking");
  const [currency, setCurrency] = useState("USD");
  const [isInNetWorth, setIsInNetWorth] = useState(true);
  const [isQuestionMarkPopup, setIsQuestionMarkPopup] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);

  useEffect(() => {
    dialogRef.current.showModal();
  }, []);

  const handleCreateAccount = async (e) => {
    e.preventDefault();

    const token = localStorage.getItem("token");
    if (!token) {
      setLoading(false);
      setError("User must be logged in");
      return;
    }

    setError(null);

    if (!name || !type || !currency){
      setError("Fill the missing requirements");
      return;
    }

    const createAccount = {
      Name: name,
      Type: type,
      Currency: currency,
      isInNetWorth: isInNetWorth
    };

    setLoading(true);

    try {
      var response = await fetch(API_ENDPOINTS.createAccount, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          Authorization: "Bearer " + token,
        },
        body: JSON.stringify(createAccount),
      });

      if (!response.ok) {
        var errorTxt = await response.text();
        setError(errorTxt || "Something went wrong");
        throw new Error(errorTxt || "Something went wrong");
      }

      const data = await response.json();


      onClose();
    } catch (error) {
      setError(error.message);
    } finally {
      setLoading(false);
    }
  };

  return (
    <dialog className="create-acc-dialog" ref={dialogRef}>
        <button className="create-close-btn" onClick={onClose}>✕</button>

        {error && <div className="create-acc-error">{error}</div>}


      <form onSubmit={handleCreateAccount}>
        <label>Name</label>
        <input
          autoFocus
          type="text"
          value={name}
          onChange={(n) => setName(n.target.value)}
        />

        <div className="label-row">
          <label>Type</label>
        <button type="button" className="question-mark" onClick={() => setIsQuestionMarkPopup(true)}>?</button>
        </div>
        <select
          value={type}
          onChange={(c) => setType(c.target.value)}
        >
         <option value="Checking">Checking</option>
            <option value="Savings">Savings</option>
            <option value="Cash">Cash</option>
            <option value="Credit Card">Credit Card</option>
            <option value="Investment">Investment</option>
            <option value="Other">Other</option>
        </select>
        

        <label>Currency</label>
        <select
          value={currency}
          onChange={(c) => setCurrency(c.target.value)}
        >
            <option value="USD">USD ($)</option>
            <option value="EUR">EUR (€)</option>
            <option value="GBP">GBP (£)</option>
            <option value="RUB">RUB (₽)</option>
            <option value="JOD">JOD (د.أ)</option>
            <option value="SAR">SAR (⃁)</option>
        </select>

        <button aria-pressed={isInNetWorth}
         className={`isInNetWorth-button ${isInNetWorth ? 'active' : ''}`}
          type="button" onClick={() => setIsInNetWorth(!isInNetWorth)}>Include in Net Worth</button>

        <button className="create-form-button" type="submit">{loading ? "Creating..." : "Create"}</button>
      </form>

      {isQuestionMarkPopup && (
                  <QuestionMarkPopup onClose={() => {setIsQuestionMarkPopup(false);}}/>
              )}
    </dialog>

  
  );
}
