import { useEffect, useRef, useState } from "react";
import { API_ENDPOINTS } from "../../../Configration/Urls";
import "/src/Css/Dashboard/BudgetPage/Budgets.css";

export default function CreateBudgetPopup({ category, onClose, subCategories = [] }) {
    const dialogRef = useRef(null);
    const [monthlyLimit, setMonthlyLimit] = useState(0);
    const [categoryId, setCategoryId] = useState(category?.id || 0);
    const [subCategoryId, setSubCategoryId] = useState(0);
    const [month, setMonth] = useState("January");
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState(null);

    useEffect(() => {
        dialogRef.current.showModal();
        setCategoryId(category.id);
    }, [category]);

    const categorySubCategories = subCategories.filter(
        (sc) => sc.categoryId === category.id
    );

    const handleCreateBudget = async (e) => {
        e.preventDefault();

        const token = localStorage.getItem("token");
        if (!token) {
            setLoading(false);
            setError("User must be logged in");
            return;
        }

        setError(null);

        if (monthlyLimit <= 0 || !categoryId || !month) {
            setError("Fill the missing requirements");
            return;
        }

        const createBudget = {
            MonthlyLimit: monthlyLimit,
            CategoryId: categoryId,
            SubCategoryId: subCategoryId > 0 ? subCategoryId : null,
            Month: month,
        };

        setLoading(true);

        try {
            const response = await fetch(API_ENDPOINTS.createBudget, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "Authorization": "Bearer " + token,
                },
                body: JSON.stringify(createBudget),
            });

            if (!response.ok) {
                const errorText = await response.text();
                setError(errorText || "Failed to create budget");
                throw new Error(errorText || "Failed to create budget");
            }

            await response.json();
            onClose();
        } catch (error) {
            setError(error.message || "Error creating budget");
        } finally {
            setLoading(false);
        }
    };

    return (
        <dialog className="createBudget-dialog" ref={dialogRef}>
            <form onSubmit={handleCreateBudget}>
                {error && <div className="create-budget-error">{error}</div>}

                <button
                    type="button"
                    className="create-close-btn"
                    onClick={() => onClose()}
                >
                    ✕
                </button>

                <label>Monthly limit:</label>
                <input
                    autoFocus
                    type="number"
                    value={monthlyLimit}
                    onChange={(e) => setMonthlyLimit(parseFloat(e.target.value) || 0)}
                />

                <label>Month:</label>
                <select value={month} onChange={(e) => setMonth(e.target.value)}>
                    <option value="January">January</option>
                    <option value="February">February</option>
                    <option value="March">March</option>
                    <option value="April">April</option>
                    <option value="May">May</option>
                    <option value="June">June</option>
                    <option value="July">July</option>
                    <option value="August">August</option>
                    <option value="September">September</option>
                    <option value="October">October</option>
                    <option value="November">November</option>
                    <option value="December">December</option>
                </select>

                {categoryId > 0 && categorySubCategories.length > 0 && (
                    <div>
                        <label className="category">Sub-Category (Optional)</label>
                        <select
                            value={subCategoryId}
                            onChange={(e) => setSubCategoryId(parseInt(e.target.value) || 0)}
                        >
                            <option value={0}>None (Parent category only)</option>
                            {categorySubCategories.map((subCategory) => (
                                <option value={subCategory.id} key={subCategory.id}>
                                    {`${subCategory.name} ${subCategory.icon}`}
                                </option>
                            ))}
                        </select>
                    </div>
                )}

                <button className="create-form-button" type="submit">
                    {loading ? "Creating..." : "Create"}
                </button>
            </form>
        </dialog>
    );
}
