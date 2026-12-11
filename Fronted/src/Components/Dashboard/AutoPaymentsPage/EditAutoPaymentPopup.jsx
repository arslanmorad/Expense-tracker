import { useEffect, useRef, useState } from "react";
import { API_ENDPOINTS } from "../../../Configration/Urls";
import "/src/Css/Dashboard/AutoPaymentsPage/AutoPaymentsButtons.css";

export default function EditAutoPaymentPopup({ accounts, categories, autoPayment, onClose }) {
    const dialogRef = useRef(null);
    const [amount, setAmount] = useState(autoPayment.amount);
    const [type, setType] = useState(autoPayment.type);
    const [frequency, setFrequency] = useState(autoPayment.frequency);
    const [nextRunDate, setNextRunDate] = useState(
        autoPayment.nextRunDate
            ? new Date(autoPayment.nextRunDate).toISOString().split("T")[0]
            : new Date().toISOString().split("T")[0]
    );
    const [accountId, setAccountId] = useState(autoPayment.accountId || 0);
    const [categoryId, setCategoryId] = useState(autoPayment.categoryId || 0);
    const [subCategoryId, setSubCategoryId] = useState(autoPayment.subCategoryId || 0);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState(null);

    useEffect(() => {
        dialogRef.current.showModal();
    }, []);

    const filteredCategories = categories.filter((c) => c.type === type);
    const selectedCategory = filteredCategories.find((c) => c.id === categoryId);
    const availableSubCategories = selectedCategory?.subCategory || [];

    const handleEditAutoPayment = async (e) => {
        e.preventDefault();

        const token = localStorage.getItem("token");
        if (!token) {
            setLoading(false);
            setError("User must be logged in");
            return;
        }

        setError(null);

        if (!accountId || !categoryId || amount <= 0 || !type || !frequency || !nextRunDate) {
            setError("Fill in the requirements");
            return;
        }

        const editAutoPayment = {
            AccountId: accountId,
            CategoryId: categoryId,
            SubCategoryId: subCategoryId > 0 ? subCategoryId : null,
            Amount: amount,
            Type: type,
            Frequency: frequency,
            NextRunDate: new Date(nextRunDate).toISOString()
        };

        setLoading(true);

        try {
            const response = await fetch(API_ENDPOINTS.updateRecurringRule(autoPayment.id), {
                method: "PUT",
                headers: {
                    "Content-Type": "application/json",
                    "Authorization": "Bearer " + token
                },
                body: JSON.stringify(editAutoPayment)
            });

            if (!response.ok) {
                const errorText = await response.text();
                setError(errorText || "Failed to edit auto payment");
                throw new Error(errorText || "Failed to edit auto payment");
            }

            await response.json();
            onClose();
        } catch (error) {
            setError(`Error editing auto payment: ${error.message}`);
        } finally {
            setLoading(false);
        }
    };

    return (
        <dialog className="editAutoPayment-dialog" ref={dialogRef}>
            <button type="button" className="closeAutoPayment" onClick={() => onClose()}>
                ✕
            </button>

            <form onSubmit={handleEditAutoPayment}>
                {error && <div className="autoPayment-error">{error}</div>}

                <label className="accountLabel">Account</label>
                <select
                    value={accountId}
                    onChange={(e) => setAccountId(parseInt(e.target.value) || 0)}
                >
                    <option value={0}>Select an account</option>
                    {accounts.map((account) => (
                        <option value={account.id} key={account.id}>
                            {`${account.name}`}
                        </option>
                    ))}
                </select>

                <div className="form-row">
                    <div>
                        <label className="frequencyLabel">Type</label>
                        <select
                            value={type}
                            onChange={(e) => {
                                setType(e.target.value);
                                setCategoryId(0);
                                setSubCategoryId(0);
                            }}
                        >
                            <option value="Expense">Expense</option>
                            <option value="Income">Income</option>
                        </select>
                    </div>

                    <div>
                        <label className="amountLabel">Amount</label>
                        <input
                            autoFocus
                            className="amountInput"
                            type="number"
                            value={amount}
                            onChange={(e) => setAmount(parseFloat(e.target.value) || 0)}
                        />
                    </div>
                </div>

                <div className="form-row">
                    <div>
                        <label className="frequencyLabel">Frequency</label>
                        <select
                            value={frequency}
                            onChange={(e) => setFrequency(e.target.value)}
                        >
                            <option value="Daily">Daily</option>
                            <option value="Weekly">Weekly</option>
                            <option value="BiWeekly">Bi-Weekly</option>
                            <option value="Monthly">Monthly</option>
                            <option value="Quarterly">Quarterly</option>
                            <option value="Yearly">Yearly</option>
                        </select>
                    </div>

                    <div>
                        <label className="nextRunDateLabel">Start Date</label>
                        <input
                            className="nextRunDateInput"
                            type="date"
                            value={nextRunDate}
                            onChange={(e) => setNextRunDate(e.target.value)}
                        />
                    </div>
                </div>

                <label className="categoryLabel">Category</label>
                <select
                    value={categoryId}
                    onChange={(e) => {
                        setCategoryId(parseInt(e.target.value) || 0);
                        setSubCategoryId(0);
                    }}
                >
                    <option value={0}>Select a category</option>
                    {filteredCategories.map((category) => (
                        <option value={category.id} key={category.id}>
                            {`${category.name} ${category.icon}`}
                        </option>
                    ))}
                </select>

                {categoryId > 0 && availableSubCategories.length > 0 && (
                    <div>
                        <label className="categoryLabel">Sub-Category (Optional)</label>
                        <select
                            value={subCategoryId}
                            onChange={(e) => setSubCategoryId(parseInt(e.target.value) || 0)}
                        >
                            <option value={0}>None (Parent category only)</option>
                            {availableSubCategories.map((subCategory) => (
                                <option value={subCategory.id} key={subCategory.id}>
                                    {`${subCategory.name} ${subCategory.icon}`}
                                </option>
                            ))}
                        </select>
                    </div>
                )}

                <button className="transaction-create-button" type="submit">
                    {loading ? "Editing..." : "Edit"}
                </button>
            </form>
        </dialog>
    );
}
